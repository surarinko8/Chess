using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 駒の持ち主から見て一番手前の行 (初期配置の行) の、空いているマスへ行く形 (退却の鐘、仕様書「カード一覧」、#135)
    /// すでに一番手前の行にいれば、同じ行のほかの空いているマスが候補になる (仕様書の文は行き先の条件だけを決めている)
    /// 行き先が空いていることだけが条件なので、間のマスは飛び越え、止まるマスだけで移動中のタイミングを呼ぶ (docs/decisions/0025 の 3-A)
    /// </summary>
    public sealed class HomeRowMoveShape : MoveShape
    {
        /// <summary>間のマスを飛び越える</summary>
        public override bool Jump => true;

        /// <summary>一番手前の行の空いているマスを、左から順に足す</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="results">足す先</param>
        protected override void Collect(GameBoard board, Piece piece, BoardPosition from, List<BoardPosition> results)
        {
            var row = piece.Owner.GetHomeRow(board.Height);
            for (var x = 0; x < board.Width; x++)
            {
                var square = new BoardPosition(x, row);
                if (IsFree(board, square))
                {
                    results.Add(square);
                }
            }
        }

        /// <summary>行き先が一番手前の行にあり、空いていれば行ける</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="destination">行き先</param>
        /// <returns>行けるなら true</returns>
        protected override bool IsDestination(GameBoard board, Piece piece, BoardPosition from, BoardPosition destination)
        {
            return destination.Y == piece.Owner.GetHomeRow(board.Height) && IsFree(board, destination);
        }
    }
}
