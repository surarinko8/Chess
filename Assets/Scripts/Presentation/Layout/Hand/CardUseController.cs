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
    /// 行き先を選ぶ移動補助カードは別の Issue で扱うので、ここでは使えないカードとして扱う (#26 のユーザーの判断)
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

        /// <summary>選んだときの手番の人 手番が替わったあとに前の選びを使わないために覚えておく</summary>
        private PlayerSide selectedSide;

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

        /// <summary>最後に使えなかった理由 <see cref="CardUseStep.Refused"/> を返したときに読む</summary>
        public CardUsability LastRefusal { get; private set; } = CardUsability.Usable;

        /// <summary>試合を指定して作る</summary>
        /// <param name="match">操作する試合</param>
        /// <exception cref="ArgumentNullException"><paramref name="match"/> が null のとき</exception>
        public CardUseController(Match<Card> match)
        {
            this.match = match ?? throw new ArgumentNullException(nameof(match));
            rangePositionsView = rangePositions.AsReadOnly();
        }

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
            // 行き先を選ぶカードは、使えても選び方がまだないので使えないとして見せる (#26 のユーザーの判断)
            if (card.UsesDestination) return CardUsability.NeedsDestination;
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
            if (!IsConfirming && HasSelection && index == SelectedIndex && IsSelectionCurrent())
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
            if (IsConfirming || !match.IsStarted || match.IsOver) return CardUseStep.Ignored;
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
            if (IsConfirming || !HasSelection) return CardUseStep.Ignored;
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

        /// <summary>選びと確認の途中を解く (右クリック、盤のクリック、手番を終えたとき、帯の中に落としたとき)</summary>
        public void Cancel()
        {
            SelectedIndex = -1;
            SelectedCard = null;
            IsConfirming = false;
            rangePositions.Clear();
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
