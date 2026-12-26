using System.Collections.Generic;
using Chess.Core.Cards;
using Chess.Core.Pieces;
using Chess.Core.Turns;

namespace Chess.Core.Matches
{
    /// <summary>
    /// 試合の中の 1 人のプレイヤーの状態 (駒・コスト・山札と手札)。<see cref="Match{TCard}"/> が両者のぶんを持つ。
    /// 外からは読むだけにし、コストや手札を変える操作は <see cref="Match{TCard}"/> を通す (手番の確認を 1 か所にするため、docs/decisions/0019)。
    /// </summary>
    /// <typeparam name="TCard">カードの型 (#21 のカードと独立させるためジェネリック)。</typeparam>
    public sealed class PlayerState<TCard>
    {
        /// <summary>どちらのプレイヤーか。</summary>
        public PlayerSide Side { get; }

        /// <summary>このプレイヤーの駒。体力もここから読む。</summary>
        public Piece Piece { get; }

        /// <summary>コストの残り。プレイヤーごとに 1 つ持つ (PlayerCards が作るときに受け取るため)。</summary>
        internal TurnCost Cost { get; }

        /// <summary>山札と捨て札。試合の始めのシャッフルに使う (ドローは <see cref="Cards"/> を通す)。</summary>
        internal DeckPile<TCard> Deck { get; }

        /// <summary>山札・手札・捨て札とドロー。</summary>
        internal PlayerCards<TCard> Cards { get; }

        /// <summary>今のコストの残り。手番でないあいだは、最後の手番の残りのまま。</summary>
        public int RemainingCost => Cost.Remaining;

        /// <summary>手札。</summary>
        public IReadOnlyList<TCard> Hand => Cards.Hand;

        /// <summary>山札の残り枚数。</summary>
        public int DeckCount => Cards.DeckCount;

        /// <summary>捨て札の枚数。</summary>
        public int DiscardCount => Cards.DiscardCount;

        /// <summary>
        /// 今のコストの残りで、駒の移動のコスト (<see cref="TurnActions.MoveCost"/>) を払えるか。
        /// 画面が「コスト不足」と「動ける先がない」を見分けるのに使う (コストの比べ方を画面に書かないため、#73)。
        /// </summary>
        public bool CanPayMoveCost => Cost.CanPay(TurnActions.MoveCost);

        /// <summary>次のドローに払うコスト (手番の 1 枚目か 2 枚目以降かで変わる)。</summary>
        public int NextDrawCost => Cards.NextDrawCost();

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
    }
}
