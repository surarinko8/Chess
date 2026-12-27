using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Moves
{
    /// <summary>
    /// ビショップの移動の規則 (docs/design/game-design.md「動ける範囲と移動のコスト」、#89、docs/decisions/0021)。
    /// 斜め4方向に何マスでも (盤の端か駒の手前まで)。1マスにつき1。
    /// 行き先の並びは、左上・右上・左下・右下の向きの順で、同じ向きの中は近い順。
    /// </summary>
    public sealed class BishopMoveRule : LineMoveRule
    {
        /// <summary>左上・右上・左下・右下。</summary>
        private static readonly (int X, int Y)[] Directions = { (-1, 1), (1, 1), (-1, -1), (1, -1) };

        /// <summary>斜めの4方向を返す。持ち主によらない。</summary>
        /// <param name="owner">駒の持ち主。使わない。</param>
        /// <returns>向きの一覧。</returns>
        protected override (int X, int Y)[] GetDirections(PlayerSide owner) => Directions;

        /// <summary>どの向きにも上限なく進める。</summary>
        /// <param name="board">盤。使わない。</param>
        /// <param name="piece">駒。使わない。</param>
        /// <param name="directionIndex">向きの位置。使わない。</param>
        /// <returns><see cref="LineMoveRule.Unlimited"/>。</returns>
        protected override int GetMaxDistance(GameBoard board, Piece piece, int directionIndex) => Unlimited;
    }
}
