using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 盤の端のマスから、同じ行か列の反対側の端のマスへ行く形 (山の隧道、仕様書「カード一覧」、#135)
    /// 左右の端にいれば同じ行の反対側、上下の端にいれば同じ列の反対側が候補になる 角は行と列の両方の端なので、候補が 2 つになる
    /// 端にいなければ候補はない 行き先が空いていることだけが条件なので、間のマスは飛び越え、止まるマスだけで移動中のタイミングを呼ぶ (docs/decisions/0025 の 3-A)
    /// </summary>
    public sealed class OppositeEdgeMoveShape : MoveShape
    {
        /// <summary>間のマスを飛び越える</summary>
        public override bool Jump => true;

        /// <summary>同じ行の反対側の端、同じ列の反対側の端の順に、空いていれば足す</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="results">足す先</param>
        protected override void Collect(GameBoard board, Piece piece, BoardPosition from, List<BoardPosition> results)
        {
            if (TryGetRowOpposite(board, from, out var rowOpposite) && IsFree(board, rowOpposite))
            {
                results.Add(rowOpposite);
            }
            if (TryGetColumnOpposite(board, from, out var columnOpposite) && IsFree(board, columnOpposite))
            {
                results.Add(columnOpposite);
            }
        }

        /// <summary>行き先が同じ行か列の反対側の端で、空いていれば行ける</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="destination">行き先</param>
        /// <returns>行けるなら true</returns>
        protected override bool IsDestination(GameBoard board, Piece piece, BoardPosition from, BoardPosition destination)
        {
            var opposite = (TryGetRowOpposite(board, from, out var rowOpposite) && rowOpposite == destination)
                || (TryGetColumnOpposite(board, from, out var columnOpposite) && columnOpposite == destination);
            return opposite && IsFree(board, destination);
        }

        /// <summary>左右の端にいれば、同じ行の反対側の端のマスを返す</summary>
        /// <param name="board">盤</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="opposite">反対側の端のマス 端にいなければ既定値</param>
        /// <returns>左右の端にいれば true</returns>
        private static bool TryGetRowOpposite(GameBoard board, BoardPosition from, out BoardPosition opposite)
        {
            var last = board.Width - 1;
            // 幅 1 の盤では左右の端が同じマスになり、反対側へは行けない
            if (last > 0 && (from.X == 0 || from.X == last))
            {
                opposite = new BoardPosition(last - from.X, from.Y);
                return true;
            }
            opposite = default;
            return false;
        }

        /// <summary>上下の端にいれば、同じ列の反対側の端のマスを返す</summary>
        /// <param name="board">盤</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="opposite">反対側の端のマス 端にいなければ既定値</param>
        /// <returns>上下の端にいれば true</returns>
        private static bool TryGetColumnOpposite(GameBoard board, BoardPosition from, out BoardPosition opposite)
        {
            var last = board.Height - 1;
            // 高さ 1 の盤では上下の端が同じマスになり、反対側へは行けない
            if (last > 0 && (from.Y == 0 || from.Y == last))
            {
                opposite = new BoardPosition(from.X, last - from.Y);
                return true;
            }
            opposite = default;
            return false;
        }
    }
}
