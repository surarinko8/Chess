using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 手札のカードを選んで使う操作の状態 (Issue #26、#22 のコメントの「使用カードの選択」)
    /// 飛び出したカードをクリックすると選び、攻撃カードなら範囲 (<see cref="RangePositions"/>) を出す 「使用する」かドラッグアンドドロップで使う
    /// 満タンの駒への回復カードは、使う前に確認 (「はい」「いいえ」) を挟む (#26 のユーザーの判断)
    /// <para>
    /// 盤・手札・コストを直接触らず、試合 (<see cref="Match{TCard}"/>) を通して使えるかを確かめ、使う (docs/decisions/0019)
    /// 使えるか・効果がないか・範囲の判定は Core に任せ、ここが持つのは「どのカードを選んでいるか」「確認の途中か」という操作の状態と、その遷移だけ
    /// 選べるのは手番の人の手札だけで、手番が替わったら前の選びは使わない
    /// 行き先を選ぶ移動補助カード (#130) は、選んで使用すると行き先を選ぶ段階 (<see cref="CardUsePhase.ChoosingDestination"/>) に入り、
    /// 候補のマス (<see cref="DestinationPositions"/>) を選ぶと (<see cref="SelectDestination"/>) そこへ使う 段階の間は何も使っておらず、<see cref="BackToSelecting"/> で戻れる (docs/decisions/0035)
    /// 千鳥足の行軍は 1 回目のあと続きの移動を選ぶ途中 (<see cref="IsFollowingUp"/>) になり、2 回目の候補を選ぶか <see cref="StopFollowUp"/> で止めるまで、ほかの操作は受け付けない (docs/decisions/0028)
    /// UnityEngine を使わないので、Tools/Presentation.Layout.Tests で Unity を起動せずにテストできる (docs/decisions/0010)
    /// </para>
    /// </summary>
    public sealed class CardUseController
    {
        /// <summary>操作する試合</summary>
        private readonly Match<Card> match;

        /// <summary>選んでいる攻撃カードの範囲 選ぶたびに作らず使い回す (docs/decisions/0016) 攻撃カードを選んでいないときは空</summary>
        private readonly List<BoardPosition> rangePositions = new List<BoardPosition>();

        /// <summary>範囲の読み取り専用の包み 外へ出す用に 1 つだけ作り、バッファの変更がそのまま見える</summary>
        private readonly IReadOnlyList<BoardPosition> rangePositionsView;

        /// <summary>選んでいる移動補助カードの行き先の候補 使い回す (docs/decisions/0016) 行き先を選ぶカードを選んでいないときは空</summary>
        private readonly List<BoardPosition> destinationPositions = new List<BoardPosition>();

        /// <summary>続きの移動 (千鳥足の行軍の 2 回目) の候補 使い回す 続きの移動を選ぶ途中でないときは空</summary>
        private readonly List<BoardPosition> followUpPositions = new List<BoardPosition>();

        /// <summary>候補の読み取り専用の包み 外へ出す用に 1 つだけ作る</summary>
        private readonly IReadOnlyList<BoardPosition> destinationPositionsView;

        /// <summary>続きの移動の候補の読み取り専用の包み</summary>
        private readonly IReadOnlyList<BoardPosition> followUpPositionsView;

        /// <summary>選んだときの手番の人 手番が替わったあとに前の選びを使わないために覚えておく</summary>
        private PlayerSide selectedSide;

        /// <summary>今の段階 行き先を選ぶ段階の間は、ほかのカードを選べず、使用も受け付けない</summary>
        public CardUsePhase Phase { get; private set; } = CardUsePhase.Selecting;

        /// <summary>行き先を選ぶ段階か (千鳥足の行軍の続きを選ぶ途中は含まない <see cref="IsFollowingUp"/>)</summary>
        public bool IsChoosingDestination => Phase == CardUsePhase.ChoosingDestination;

        /// <summary>選んでいるカードの、手札の中での添え字 選んでいなければ -1</summary>
        public int SelectedIndex { get; private set; } = -1;

        /// <summary>選んでいるカード 選んでいなければ null</summary>
        public Card SelectedCard { get; private set; }

        /// <summary>カードを選んでいるか</summary>
        public bool HasSelection => SelectedCard != null;

        /// <summary>使う前の確認 (「はい」「いいえ」) の答えを待っているか 待っている間はほかのカードを選べない</summary>
        public bool IsConfirming { get; private set; }

        /// <summary>
        /// 選んでいる攻撃カードの範囲のマス (自分の駒の位置と向きから Core が求めたもの、盤の外は含まない)
        /// 攻撃カードを選んでいないときは空 範囲を選ぶ攻撃カード (#70) はまだないので、攻撃カードはすべて選んだ時点で範囲がわかる
        /// </summary>
        public IReadOnlyList<BoardPosition> RangePositions => rangePositionsView;

        /// <summary>
        /// 光らせる行き先の候補のマス (Core が求めたもの) 続きの移動を選ぶ途中は 2 回目の候補、行き先を選ぶ段階はそのカードの候補、それ以外は空
        /// </summary>
        public IReadOnlyList<BoardPosition> DestinationPositions => HasFollowUp ? followUpPositionsView : destinationPositionsView;

        /// <summary>続きの移動 (千鳥足の行軍の 2 回目) を選ぶ途中か 途中は「ここで止める」を出し、ほかの操作を受け付けない</summary>
        public bool IsFollowingUp => HasFollowUp;

        /// <summary>最後に使えなかった理由 <see cref="CardUseStep.Refused"/> を返したときに読む</summary>
        public CardUsability LastRefusal { get; private set; } = CardUsability.Usable;

        /// <summary>試合を指定して作る</summary>
        /// <param name="match">操作する試合</param>
        /// <exception cref="ArgumentNullException"><paramref name="match"/> が null のとき</exception>
        public CardUseController(Match<Card> match)
        {
            this.match = match ?? throw new ArgumentNullException(nameof(match));
            rangePositionsView = rangePositions.AsReadOnly();
            destinationPositionsView = destinationPositions.AsReadOnly();
            followUpPositionsView = followUpPositions.AsReadOnly();
        }

        /// <summary>試合が続きの移動を選ぶ途中か</summary>
        private bool HasFollowUp => match.IsStarted && match.HasFollowUpMove;

        /// <summary>手番の人の手札</summary>
        private IReadOnlyList<Card> Hand => match.GetPlayer(match.ActivePlayer).Hand;

        /// <summary>
        /// 手番の人の手札の index 枚目のカードを今使えるかを返す 状態は変えない
        /// 画面が手札を出し直すとき (操作の結果を反映するとき) に、カードごとに呼ぶ
        /// </summary>
        /// <param name="index">手札の添え字</param>
        /// <returns>使えるか、使えない理由</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> が手札の範囲にないとき</exception>
        public CardUsability GetUsability(int index)
        {
            IReadOnlyList<Card> hand = Hand;
            if (index < 0 || index >= hand.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "手札の添え字は 0 から枚数 - 1 まで");
            }
            if (!match.IsStarted || match.IsOver || match.HasFollowUpMove) return CardUsability.Unavailable;
            Card card = hand[index];
            // 行き先を選ぶカードも、候補が 1 つでもあれば使える (Core の CheckUseCard がそう答える、docs/decisions/0028)
            return ToUsability(match.CheckUseCard(match.ActivePlayer, card));
        }

        /// <summary>
        /// カードをクリックしたときの遷移 選んでいるカードをもう一度選ぶと選びを解き、ほかのカードなら選び直す
        /// 確認の途中は何もしない
        /// </summary>
        /// <param name="index">手番の人の手札の添え字 範囲の外なら何もしない</param>
        /// <returns>何が起きたか</returns>
        public CardUseStep Toggle(int index)
        {
            if (!IsConfirming && !IsChoosingDestination && HasSelection && index == SelectedIndex && IsSelectionCurrent())
            {
                Cancel();
                return CardUseStep.Cancelled;
            }
            return Select(index);
        }

        /// <summary>
        /// カードを選ぶ 選んでいるカードと同じなら選んだまま (ドラッグで持ち上げたときに使う) 攻撃カードなら範囲を求める
        /// 使えないカードも選べる (範囲を見られる) 使えるかは使うときに確かめる 確認の途中、試合の前後は何もしない
        /// </summary>
        /// <param name="index">手番の人の手札の添え字 範囲の外なら何もしない</param>
        /// <returns>選んだら <see cref="CardUseStep.Selected"/>、選べなければ <see cref="CardUseStep.Ignored"/></returns>
        public CardUseStep Select(int index)
        {
            // 続きの移動を選ぶ途中は、ほかのカードを選ばせない (docs/decisions/0028)
            // 行き先を選ぶ段階も、戻るまではカードを替えさせない (docs/decisions/0035)
            if (IsConfirming || IsChoosingDestination || !match.IsStarted || match.IsOver || match.HasFollowUpMove) return CardUseStep.Ignored;
            IReadOnlyList<Card> hand = Hand;
            if (index < 0 || index >= hand.Count) return CardUseStep.Ignored;
            Card card = hand[index];
            SelectedIndex = index;
            SelectedCard = card;
            selectedSide = match.ActivePlayer;
            if (card is AttackCard attack)
            {
                // 範囲は駒の位置と向きで決まるので、選んだ時点の盤から求める 選び直すまで盤は変わらない (変わる操作のあとは選びを解く)
                // 乱数で選ぶ範囲 (流れ星) は、使う前は選ばれうるマスを見せ、乱数の並びを進めない (#137)
                attack.Range.GetCandidatePositions(match.CreateCardQueryContext(card), rangePositions);
            }
            else
            {
                rangePositions.Clear();
            }
            return CardUseStep.Selected;
        }

        /// <summary>
        /// 選んでいるカードを使う (「使用する」ボタンと、手札の帯より上に落としたとき)
        /// 満タンの駒への回復カードは使わずに確認の途中にする 使えないカードは使わずに理由を残す 使えたら選びを解く
        /// </summary>
        /// <returns>何が起きたか</returns>
        public CardUseStep RequestUse()
        {
            if (IsConfirming || IsChoosingDestination || !HasSelection) return CardUseStep.Ignored;
            if (!IsSelectionCurrent())
            {
                // 選んだあとに手番が替わったか手札が変わったときは、別のカードを使ってしまわないよう選びを解く
                Cancel();
                return CardUseStep.Ignored;
            }
            CardUsability usability = GetUsability(SelectedIndex);
            if (usability != CardUsability.Usable)
            {
                LastRefusal = usability;
                return CardUseStep.Refused;
            }
            // 行き先を選ぶカードは、使うことと行き先を選ぶことを別の段階にする (docs/decisions/0035)
            // ここでは使わずに段階に入り、候補を求める 選んだあとに盤が変わっても、入るときの盤から求めるので古くならない
            if (SelectedCard.UsesDestination)
            {
                match.GetCardDestinations(SelectedCard, destinationPositions);
                Phase = CardUsePhase.ChoosingDestination;
                return CardUseStep.ChoosingDestination;
            }
            // 満タンでも使えるが、効果がないことを確認してから使う (#21、#26 のユーザーの判断)
            if (SelectedCard is HealCard heal && heal.HasNoEffect(match.CreateCardQueryContext(heal)))
            {
                IsConfirming = true;
                return CardUseStep.NeedsConfirmation;
            }
            return Use();
        }

        /// <summary>確認で「はい」が選ばれたとき 選んでいるカードを使う 確認の途中でなければ何もしない</summary>
        /// <returns>何が起きたか</returns>
        public CardUseStep Confirm()
        {
            if (!IsConfirming) return CardUseStep.Ignored;
            IsConfirming = false;
            if (!IsSelectionCurrent())
            {
                Cancel();
                return CardUseStep.Ignored;
            }
            return Use();
        }

        /// <summary>確認で「いいえ」が選ばれたとき 使わずに確認を閉じ、カードは選んだままにする 確認の途中でなければ何もしない</summary>
        /// <returns>確認を閉じたら <see cref="CardUseStep.Selected"/>、途中でなければ <see cref="CardUseStep.Ignored"/></returns>
        public CardUseStep Decline()
        {
            if (!IsConfirming) return CardUseStep.Ignored;
            IsConfirming = false;
            return CardUseStep.Selected;
        }

        /// <summary>
        /// 選びと確認の途中を解く (右クリック、盤のクリック、手番を終えたとき、帯の中に落としたとき)
        /// 続きの移動を選ぶ途中は解かない (選ぶか止めるまで続く、docs/decisions/0028)
        /// </summary>
        public void Cancel()
        {
            SelectedIndex = -1;
            SelectedCard = null;
            IsConfirming = false;
            Phase = CardUsePhase.Selecting;
            rangePositions.Clear();
            destinationPositions.Clear();
        }

        /// <summary>
        /// 行き先を選ぶ段階を取り消して、カードを選んだ手札の段階に戻る (右クリックと「戻る」) 何も使っていないので、コストもカードも変わらない
        /// </summary>
        /// <returns>戻ったら <see cref="CardUseStep.Selected"/>、行き先を選ぶ段階でなければ <see cref="CardUseStep.Ignored"/></returns>
        public CardUseStep BackToSelecting()
        {
            if (!IsChoosingDestination) return CardUseStep.Ignored;
            Phase = CardUsePhase.Selecting;
            destinationPositions.Clear();
            return CardUseStep.Selected;
        }
        /// <summary>
        /// マスが、今光らせている行き先の候補か (続きの移動を選ぶ途中なら 2 回目の候補、そうでなければ選んでいるカードの候補)
        /// 盤のクリックや、カードを盤に落としたときに、行き先として使うか別の操作に回すかを決めるのに使う 状態は変えない
        /// </summary>
        /// <param name="position">調べるマス</param>
        /// <returns>候補なら true</returns>
        public bool IsDestination(BoardPosition position)
        {
            if (IsConfirming) return false;
            if (!HasFollowUp && !(IsChoosingDestination && IsSelectionCurrent())) return false;
            IReadOnlyList<BoardPosition> candidates = DestinationPositions;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Equals(position)) return true;
            }
            return false;
        }

        /// <summary>
        /// 行き先のマスを選ぶ 続きの移動を選ぶ途中なら 2 回目をそこへ動かし、そうでなければ選んでいる移動補助カードをそこへ使う
        /// 行き先を選ぶ段階か続きの移動を選ぶ途中でなければ何もしない 候補でないマスも何もしない (呼び出し側が <see cref="IsDestination"/> で先に分けられる)
        /// カードを使えたら選びを解く 千鳥足の行軍で 2 回目の候補があれば、続きの移動を選ぶ途中になる
        /// </summary>
        /// <param name="position">選んだマス</param>
        /// <returns>
        /// 候補でなければ <see cref="CardUseStep.Ignored"/> 続きの途中になれば <see cref="CardUseStep.FollowUpPending"/>、使えた (動かした) なら <see cref="CardUseStep.Used"/>
        /// 試合に断られたら <see cref="CardUseStep.Refused"/> (理由は <see cref="LastRefusal"/>)
        /// </returns>
        public CardUseStep SelectDestination(BoardPosition position)
        {
            if (!IsDestination(position)) return CardUseStep.Ignored;
            if (HasFollowUp)
            {
                MatchActionResult followResult = match.TryFollowUpMove(match.ActivePlayer, position);
                if (followResult != MatchActionResult.Success)
                {
                    LastRefusal = CardUsability.CannotApply;
                    return CardUseStep.Refused;
                }
                followUpPositions.Clear();
                return CardUseStep.Used;
            }
            MatchActionResult result = match.TryUseCard(match.ActivePlayer, SelectedCard, position);
            if (result != MatchActionResult.Success)
            {
                LastRefusal = ToUsability(result);
                return CardUseStep.Refused;
            }
            Cancel();
            if (!match.HasFollowUpMove) return CardUseStep.Used;
            // 使った直後の盤から、2 回目の候補を 1 回だけ求める
            match.GetFollowUpMoveDestinations(followUpPositions);
            return CardUseStep.FollowUpPending;
        }

        /// <summary>続きの移動 (千鳥足の行軍の 2 回目) を、選ばずに止める (「ここで止める」)</summary>
        /// <returns>止めたら <see cref="CardUseStep.Used"/>、続きの移動を選ぶ途中でなければ <see cref="CardUseStep.Ignored"/></returns>
        public CardUseStep StopFollowUp()
        {
            if (!HasFollowUp) return CardUseStep.Ignored;
            if (match.StopFollowUpMove(match.ActivePlayer) != MatchActionResult.Success) return CardUseStep.Ignored;
            followUpPositions.Clear();
            return CardUseStep.Used;
        }

        /// <summary>選んでいるカードを試合に渡して使う 使えたら選びを解き、使えなければ理由を残す</summary>
        /// <returns>何が起きたか</returns>
        private CardUseStep Use()
        {
            MatchActionResult result = match.TryUseCard(match.ActivePlayer, SelectedCard);
            if (result == MatchActionResult.Success)
            {
                Cancel();
                return CardUseStep.Used;
            }
            LastRefusal = ToUsability(result);
            return CardUseStep.Refused;
        }

        /// <summary>選んだときと同じ手番で、同じ添え字に同じカードがあるか (選んだあとに手番や手札が変わっていないか)</summary>
        /// <returns>選びがまだ使えれば true</returns>
        private bool IsSelectionCurrent()
        {
            if (!HasSelection || match.IsOver || selectedSide != match.ActivePlayer) return false;
            IReadOnlyList<Card> hand = Hand;
            return SelectedIndex < hand.Count && ReferenceEquals(hand[SelectedIndex], SelectedCard);
        }

        /// <summary>試合の操作の結果を、画面で見分けたい理由にまとめる</summary>
        /// <param name="result">試合の操作の結果</param>
        /// <returns>使えるか、使えない理由</returns>
        private static CardUsability ToUsability(MatchActionResult result)
        {
            switch (result)
            {
                case MatchActionResult.Success: return CardUsability.Usable;
                case MatchActionResult.NotEnoughCost: return CardUsability.NotEnoughCost;
                case MatchActionResult.MatchOver:
                case MatchActionResult.FollowUpMovePending:
                case MatchActionResult.NotYourTurn:
                    return CardUsability.Unavailable;
                default:
                    // 効果を与えられない・手札にないなど、カードを使えない理由はまとめて「使えない」にする
                    return CardUsability.CannotApply;
            }
        }
    }
}
