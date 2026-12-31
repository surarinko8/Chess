using System;
using System.Collections.Generic;
using Chess.Core.Config;
using Chess.Core.Turns;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 1 人のプレイヤーの山札・手札・捨て札とドロー (docs/design/game-design.md「デッキと手札」「ターンとコスト」)。
    /// ドローは手番の中でコストを払い、1 枚目は <see cref="GameConfig.FirstDrawCost"/>、2 枚目以降は
    /// <see cref="GameConfig.ExtraDrawCost"/>。手札が上限のときは引けない (Q-09)。
    /// 手番の始めに <see cref="StartTurn"/> を呼んでドロー回数を数え直すのはターン進行 (#23) の役目。
    /// </summary>
    /// <typeparam name="TCard">カードの型。</typeparam>
    public sealed class PlayerCards<TCard>
    {
        /// <summary>山札と捨て札。</summary>
        private readonly DeckPile<TCard> _pile;

        /// <summary>手札。</summary>
        private readonly List<TCard> _hand = new List<TCard>();

        /// <summary>枚数の設定。</summary>
        private readonly GameConfig _config;

        /// <summary>ドローに払うコスト。移動・カード使用と共用。</summary>
        private readonly TurnCost _cost;

        /// <summary>この手番に使ったカード 「1回の手番に1枚だけ使える」の確かめに使う 手番ごとに作り直さず、空にして使い回す</summary>
        private readonly List<TCard> _playedThisTurn = new List<TCard>();

        /// <summary>手札。</summary>
        public IReadOnlyList<TCard> Hand => _hand;

        /// <summary>山札の残り枚数。</summary>
        public int DeckCount => _pile.DeckCount;

        /// <summary>捨て札の枚数。</summary>
        public int DiscardCount => _pile.DiscardCount;

        /// <summary>この手番でコストを払ってドローした回数。</summary>
        public int DrawsThisTurn { get; private set; }

        /// <summary>手札の上限枚数 (GameConfig.HandLimit) 効果の部品が「上限まで引く」に使う</summary>
        public int HandLimit => _config.HandLimit;

        /// <summary>作る。</summary>
        /// <param name="pile">山札と捨て札。</param>
        /// <param name="cost">コスト。</param>
        /// <param name="config">枚数の設定。</param>
        /// <exception cref="ArgumentNullException">引数が null のとき。</exception>
        public PlayerCards(DeckPile<TCard> pile, TurnCost cost, GameConfig config)
        {
            _pile = pile ?? throw new ArgumentNullException(nameof(pile));
            _cost = cost ?? throw new ArgumentNullException(nameof(cost));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        /// <summary>
        /// 手番の始めにドロー回数を 0 に数え直す。呼ぶのはターン進行 (#23)。
        /// この手番に使ったカードの記録も消す
        /// </summary>
        public void StartTurn()
        {
            DrawsThisTurn = 0;
            _playedThisTurn.Clear();
        }

        /// <summary>このカードを今の手番で使ったか (<see cref="TryPlay"/> で成功したか) を返す 手番を始め直すと false に戻る</summary>
        /// <param name="card">調べるカード</param>
        /// <returns>使っていれば true</returns>
        public bool HasPlayedThisTurn(TCard card)
        {
            return _playedThisTurn.Contains(card);
        }

        /// <summary>次のドローに払うコスト (1 枚目か 2 枚目以降かで変わる)。</summary>
        /// <returns>払うコスト。</returns>
        public int NextDrawCost()
        {
            return DrawsThisTurn == 0 ? _config.FirstDrawCost : _config.ExtraDrawCost;
        }

        /// <summary>コストを払って 1 枚引く。失敗したときは山札・手札・コストを変えない。</summary>
        /// <returns>結果。</returns>
        public DrawResult TryDraw()
        {
            return TryDraw(NextDrawCost());
        }

        /// <summary>
        /// 引けるか (手札が上限でなく、山札か捨て札にカードがあるか) を返す コストは見ない 状態は変えない
        /// 試合がドロー時の処理 (docs/decisions/0025) を、引けるときだけ呼ぶために使う
        /// </summary>
        /// <returns>引けるなら <see cref="DrawResult.Success"/>、引けないならその理由</returns>
        public DrawResult CheckDraw()
        {
            if (_hand.Count >= _config.HandLimit)
            {
                return DrawResult.HandFull;
            }
            return _pile.HasCards ? DrawResult.Success : DrawResult.NoCards;
        }

        /// <summary>
        /// 払うコストを指定して 1 枚引く ドローの回数は 1 増える 失敗したときは山札・手札・コストを変えない
        /// 試合がドロー時の処理で変えたコスト (霧の帳など、docs/decisions/0025) を払うために使う
        /// </summary>
        /// <param name="cost">払うコスト 0 以上</param>
        /// <returns>結果</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="cost"/> が負のとき</exception>
        public DrawResult TryDraw(int cost)
        {
            if (cost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cost), cost, "コストは 0 以上");
            }
            var check = CheckDraw();
            if (check != DrawResult.Success)
            {
                return check;
            }
            // 山札の入れ替え (シャッフル) は元に戻せないので、コストを確かめてから引く
            if (!_cost.TryPay(cost))
            {
                return DrawResult.NotEnoughCost;
            }
            _pile.TryTakeTop(out var card);
            _hand.Add(card);
            DrawsThisTurn++;
            return DrawResult.Success;
        }

        /// <summary>
        /// コストなしで最大 count 枚引く。最初の手札と後攻の追加ドロー用 (配る処理は #23)。
        /// カードの効果で引くときもこれを使う (効果で引くときはコストを払わず、ドローの回数にも数えない #107 で決定)
        /// 手札の上限か、引けるカードがなくなったら止める。ドロー回数は増やさない。
        /// </summary>
        /// <param name="count">引きたい枚数。</param>
        /// <returns>実際に引いた枚数。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> が負のとき。</exception>
        public int DrawFree(int count)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "枚数は 0 以上。");
            }
            var drawn = 0;
            while (drawn < count && _hand.Count < _config.HandLimit && _pile.TryTakeTop(out var card))
            {
                _hand.Add(card);
                drawn++;
            }
            return drawn;
        }

        /// <summary>
        /// 手札のカードをコストを払って使い、捨て札に置く (docs/design/game-design.md「デッキと手札」「ターンとコスト」)。
        /// 手札にないときとコストが足りないときは、手札・捨て札・コストを変えない。
        /// コストはカードの型に依存しないよう呼び出し側が渡す (<see cref="Card"/> なら <see cref="Card.Cost"/>)。
        /// 効果は与えない。<see cref="Card"/> を効果ごと使うときは <see cref="CardActions.TryUse"/> を使う。
        /// </summary>
        /// <param name="card">使うカード。</param>
        /// <param name="cost">払うコスト。0 以上。</param>
        /// <returns>結果。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="cost"/> が負のとき。</exception>
        public PlayResult TryPlay(TCard card, int cost)
        {
            // 負のコストは呼び出し側の誤りで CanPay が例外にする。手札の有無にかかわらず止めるため、先に調べる。
            var canPay = _cost.CanPay(cost);
            if (!_hand.Contains(card))
            {
                return PlayResult.NotInHand;
            }
            if (!canPay)
            {
                return PlayResult.NotEnoughCost;
            }
            _cost.TryPay(cost);
            Discard(card);
            _playedThisTurn.Add(card);
            return PlayResult.Success;
        }

        /// <summary>
        /// カードを山札から引かずに手札の最後に足す 手札が上限なら足さない コストもドローの回数も変えない
        /// デバッグ用の口 (<see cref="Matches.MatchDebug"/>、#146、docs/decisions/0039) だけが使い、通常の試合の流れからは呼ばない
        /// </summary>
        /// <param name="card">足すカード</param>
        /// <returns>足したら true、手札が上限なら false</returns>
        internal bool AddToHand(TCard card)
        {
            if (_hand.Count >= _config.HandLimit)
            {
                return false;
            }
            _hand.Add(card);
            return true;
        }

        /// <summary>手札のカードをコストを払わずに捨て札に置く。コストを払って使うときは <see cref="TryPlay"/> を使う。</summary>
        /// <param name="card">捨てるカード。</param>
        /// <returns>手札にあって捨てられたら true。</returns>
        public bool Discard(TCard card)
        {
            if (!_hand.Remove(card))
            {
                return false;
            }
            _pile.AddToDiscard(card);
            return true;
        }
    }
}
