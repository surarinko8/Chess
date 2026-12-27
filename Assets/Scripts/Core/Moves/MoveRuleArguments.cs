using System;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Moves
{
    /// <summary>
    /// 移動の規則 (<see cref="IMoveRule"/>) の実装が共通で行う引数の確認。規則ごとに同じ例外を投げるよう 1 か所にまとめる。
    /// </summary>
    internal static class MoveRuleArguments
    {
        /// <summary>盤と駒が null でなく、駒が盤上にあることを確かめ、駒の今の位置を返す。</summary>
        /// <param name="board">盤。</param>
        /// <param name="piece">駒。</param>
        /// <returns>駒の今の位置。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="board"/> か <paramref name="piece"/> が null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき。</exception>
        internal static BoardPosition RequirePosition(GameBoard board, Piece piece)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (piece == null) throw new ArgumentNullException(nameof(piece));
            if (!board.TryGetPosition(piece, out var from))
            {
                throw new ArgumentException("その駒は盤上にない。", nameof(piece));
            }
            return from;
        }

        /// <summary>マスが盤の中で、駒がいないか (行き先や通り道にできるか)。</summary>
        /// <param name="board">盤。</param>
        /// <param name="position">調べるマス。</param>
        /// <returns>盤の中の空いたマスなら true。</returns>
        internal static bool IsFree(GameBoard board, BoardPosition position)
        {
            return board.Contains(position) && !board.TryGetPieceAt(position, out _);
        }
    }
}
