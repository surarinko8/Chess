using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 盤の駒の変化 (<see cref="PiecePlacementTracker"/> が求めた差分) を受け取る側。
    /// 駒の表示 (BoardView) が実装し、変わった駒の見た目だけを直す (docs/decisions/0013)。
    /// </summary>
    public interface IPiecePlacementListener
    {
        /// <summary>
        /// 駒が盤に現れた。前回の同期では盤になかった駒 (最初の同期の全駒、後から置かれた駒、盤に戻った駒)。
        /// </summary>
        /// <param name="piece">現れた駒。</param>
        /// <param name="position">駒のいるマス。</param>
        void OnPieceAppeared(Piece piece, BoardPosition position);

        /// <summary>前回の同期から、駒のいるマスが変わった。</summary>
        /// <param name="piece">動いた駒。</param>
        /// <param name="position">新しいマス。</param>
        void OnPieceMoved(Piece piece, BoardPosition position);

        /// <summary>前回の同期では盤にあった駒が、盤からいなくなった。</summary>
        /// <param name="piece">いなくなった駒。</param>
        void OnPieceRemoved(Piece piece);
    }
}
