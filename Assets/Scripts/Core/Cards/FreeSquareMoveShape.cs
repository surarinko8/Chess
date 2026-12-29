using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 盤の空いているマスのどこへでも行く形 (王の抜け道、#109)
    /// 間のマスは関係なく、止まるマスだけで移動中のタイミングを呼ぶ (docs/decisions/0025 の 3-A)
    /// </summary>
    public sealed class FreeSquareMoveShape : MoveShape
    {
        /// <summary>間のマスを飛び越える</summary>
        public override bool Jump => true;

        /// <summary>盤の空いているマスを、下の行から順に左から足す 駒の今のマスは駒がいるので入らない</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="results">足す先</param>
        protected override void Collect(GameBoard board, Piece piece, BoardPosition from, List<BoardPosition> results)
        {
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var square = new BoardPosition(x, y);
                    if (IsFree(board, square))
                    {
                        results.Add(square);
                    }
                }
            }
        }

        /// <summary>行き先が盤の中で空いていれば行ける</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="destination">行き先</param>
        /// <returns>行けるなら true</returns>
        protected override bool IsDestination(GameBoard board, Piece piece, BoardPosition from, BoardPosition destination)
        {
            return IsFree(board, destination);
        }
    }
}
