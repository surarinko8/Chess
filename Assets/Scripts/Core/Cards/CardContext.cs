using System;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// カードを使う場面。効果を与えるときに必要なもの (使った駒と盤) をまとめて渡す (docs/decisions/0018)。
    /// 試合全体の状態はターン進行 (#23) が持つので、ここには入れない。攻撃範囲 (#22) などで必要なものが増えたら足す。
    /// </summary>
    public sealed class CardContext
    {
        /// <summary>カードを使った駒 (使ったプレイヤーの駒)。回復カードはこの駒を回復する。</summary>
        public Piece User { get; }

        /// <summary>盤。駒の位置はここから引く (docs/decisions/0007)。</summary>
        public GameBoard Board { get; }

        /// <summary>使った駒と盤を指定して作る。</summary>
        /// <param name="user">カードを使った駒。</param>
        /// <param name="board">盤。</param>
        /// <exception cref="ArgumentNullException">引数が null のとき。</exception>
        public CardContext(Piece user, GameBoard board)
        {
            User = user ?? throw new ArgumentNullException(nameof(user));
            Board = board ?? throw new ArgumentNullException(nameof(board));
        }
    }
}
