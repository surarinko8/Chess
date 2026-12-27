using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Moves
{
    /// <summary>
    /// キングの移動の規則 (docs/design/game-design.md「動ける範囲と移動のコスト」、#89、docs/decisions/0021)。
    /// 上下左右と斜めの8方向に1マス。1マスにつき1。特殊能力 (Q-13) は移動の規則に含めない (#88 で決める)。
    /// 行き先の並びは、上・下・左・右・左上・右上・左下・右下の順。
    /// </summary>
    public sealed class KingMoveRule : LineMoveRule
    {
        /// <summary>1回の移動で進める最大のマス数。</summary>
        public const int MaxDistance = 1;

        /// <summary>上・下・左・右・左上・右上・左下・右下。</summary>
        private static readonly (int X, int Y)[] Directions =
        {
            (0, 1), (0, -1), (-1, 0), (1, 0), (-1, 1), (1, 1), (-1, -1), (1, -1),
        };

        /// <summary>8方向を返す。持ち主によらない。</summary>
        /// <param name="owner">駒の持ち主。使わない。</param>
        /// <returns>向きの一覧。</returns>
        protected override (int X, int Y)[] GetDirections(PlayerSide owner) => Directions;

        /// <summary>どの向きにも1マスまで。</summary>
        /// <param name="board">盤。使わない。</param>
        /// <param name="piece">駒。使わない。</param>
        /// <param name="directionIndex">向きの位置。使わない。</param>
        /// <returns><see cref="MaxDistance"/>。</returns>
        protected override int GetMaxDistance(GameBoard board, Piece piece, int directionIndex) => MaxDistance;
    }
}
