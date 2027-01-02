using System;
using System.Collections.Generic;
using Chess.Core.Cards;
using Chess.Core.Pieces;
using Chess.Core.Timings;
using Chess.Core.Turns;

namespace Chess.Core.Matches
{
    /// <summary>
    /// 試合の中の 1 人のプレイヤーの状態 (駒・コスト・山札と手札)。<see cref="Match{TCard}"/> が両者のぶんを持つ。
    /// 外からは読むだけにし、コストや手札を変える操作は <see cref="Match{TCard}"/> を通す (手番の確認を 1 か所にするため、docs/decisions/0019)。
    /// カードの効果の部品からは、型引数のない基底 (<see cref="CardPlayer"/>) として触れる (docs/decisions/0024)
    /// </summary>
    /// <typeparam name="TCard">カードの型 (#21 のカードと独立させるためジェネリック)。</typeparam>
    public sealed class PlayerState<TCard> : CardPlayer
    {
        /// <summary>どちらのプレイヤーか。</summary>
        public override PlayerSide Side { get; }

        /// <summary>このプレイヤーの駒。体力もここから読む。</summary>
        public override Piece Piece { get; }

        /// <summary>コストの残り。プレイヤーごとに 1 つ持つ (PlayerCards が作るときに受け取るため)。</summary>
        internal TurnCost Cost { get; }

        /// <summary>山札と捨て札。試合の始めのシャッフルに使う (ドローは <see cref="Cards"/> を通す)。</summary>
        internal DeckPile<TCard> Deck { get; }

        /// <summary>山札・手札・捨て札とドロー。</summary>
        internal PlayerCards<TCard> Cards { get; }

        /// <summary>今のコストの残り。手番でないあいだは、最後の手番の残りのまま。</summary>
        public override int RemainingCost => Cost.Remaining;

        /// <summary>この人の手番に払ったコストの合計 手番のコストが数え、自分の手番の始め (コストの補充) で 0 に戻る</summary>
        public override int CostPaidThisTurn => Cost.PaidThisTurn;

        /// <summary>この手番の、通常の移動にだけ使える残り (追い風、#135) 手番のコストが持ち、手番の終わりに 0 に戻る</summary>
        public override int MoveOnlyCost => Cost.MoveOnlyRemaining;

        /// <summary>手札。</summary>
        public IReadOnlyList<TCard> Hand => Cards.Hand;

        /// <summary>手札の枚数</summary>
        public override int HandCount => Cards.Hand.Count;

        /// <summary>手札の上限枚数 (GameConfig.HandLimit)</summary>
        public override int HandLimit => Cards.HandLimit;

        /// <summary>山札の残り枚数。</summary>
        public override int DeckCount => Cards.DeckCount;

        /// <summary>捨て札の枚数。</summary>
        public override int DiscardCount => Cards.DiscardCount;

        /// <summary>
        /// 次のドローに払うコスト (手番の 1 枚目か 2 枚目以降かで変わる)。
        /// ドロー時の処理 (霧の帳など) で変わったあとの値 (docs/decisions/0025)
        /// </summary>
        public int NextDrawCost => Timings == null ? Cards.NextDrawCost() : Timings.RaiseDraw(this, DrawKind.Normal, Cards.NextDrawCost());

        /// <summary>
        /// 試合のタイミング (docs/decisions/0025) 試合が両者の状態を作ったあとにつなぐ
        /// 効果で引くときのドロー時と、次のドローのコストの問い合わせに使う
        /// </summary>
        internal EffectTimings Timings { get; set; }

        /// <summary>状態を作る。作るのは <see cref="Match{TCard}"/> だけ。</summary>
        /// <param name="side">どちらのプレイヤーか。</param>
        /// <param name="piece">駒。</param>
        /// <param name="cost">コスト。</param>
        /// <param name="deck">山札と捨て札。<paramref name="cards"/> が使うものと同じ。</param>
        /// <param name="cards">山札・手札・捨て札。</param>
        internal PlayerState(PlayerSide side, Piece piece, TurnCost cost, DeckPile<TCard> deck, PlayerCards<TCard> cards)
        {
            Side = side;
            Piece = piece;
            Cost = cost;
            Deck = deck;
            Cards = cards;
        }

        /// <summary>このカードを今の手番で使ったかを返す 手札の型でないカードは、この手札では使えないので false</summary>
        /// <param name="card">調べるカード</param>
        /// <returns>今の手番で使っていれば true</returns>
        public override bool HasUsedThisTurn(Card card)
        {
            return card is TCard typed && Cards.HasPlayedThisTurn(typed);
        }

        /// <summary>カードの効果で最大 count 枚引く コストを払わず、ドローの回数にも数えない (#107 で決定) 1 枚ごとにドロー時を知らせる</summary>
        /// <param name="count">引きたい枚数 0 以上</param>
        /// <returns>実際に引いた枚数</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> が負のとき</exception>
        internal override int DrawByEffect(int count)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "枚数は 0 以上");
            }
            var drawn = 0;
            // 効果で引くときもドロー時を 1 枚ごとに呼ぶ (ユーザーの判断、docs/decisions/0025) 引けないときは呼ばない
            while (drawn < count && Cards.CheckDraw() == DrawResult.Success)
            {
                Timings?.RaiseDraw(this, DrawKind.Effect, 0);
                drawn += Cards.DrawFree(1);
            }
            return drawn;
        }

        /// <summary>この手番に使えるコストを足す</summary>
        /// <param name="amount">足す量 0 以上</param>
        internal override void AddCost(int amount)
        {
            Cost.Add(amount);
        }

        /// <summary>この手番の、通常の移動にだけ使える残りを足す</summary>
        /// <param name="amount">足す量 0 以上</param>
        internal override void AddMoveOnlyCost(int amount)
        {
            Cost.AddMoveOnly(amount);
        }

        /// <summary>手札から乱数で選んだ 1 枚を、コストを払わずに捨て札に置く 手札が空なら何もしない</summary>
        /// <param name="random">選ぶのに使う乱数</param>
        /// <returns>捨てたら true、手札が空なら false</returns>
        /// <exception cref="ArgumentNullException"><paramref name="random"/> が null のとき</exception>
        internal override bool DiscardRandomFromHand(Random random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var hand = Cards.Hand;
            if (hand.Count == 0)
            {
                return false;
            }
            // 同じカードは同じインスタンスなので、捨てるのは選んだ位置の 1 枚と同じカードの 1 枚 (どれを捨てても同じ)
            return Cards.Discard(hand[random.Next(hand.Count)]);
        }
    }
}
