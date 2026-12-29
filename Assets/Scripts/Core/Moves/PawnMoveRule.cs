using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Moves
{
    /// <summary>
    /// ポーンの移動の規則 (docs/design/game-design.md「動ける範囲と移動のコスト」「特殊能力」、#89、docs/decisions/0021)。
    /// 前 (相手のいる向き) に1マス。その駒の最初の移動だけ前に2マスまで。特殊能力で左右と後ろにも1マス。
    /// コストは1マスにつき1。ただし最初の移動で前に2マス進むときも1 (#123)。
    /// <para>
    /// 「最初の移動」かは、盤の記録 (<see cref="GameBoard.HasMoved"/>) で決める。初期配置は数えず、カードの効果による移動も数える (docs/decisions/0021)。
    /// 前に2マス進むときも、1マス目に駒がいれば通り抜けられない。
    /// 行き先の並びは、前・左・右・後ろの向きの順 (左右は駒から見た向き) で、前の中は近い順。
    /// </para>
    /// </summary>
    public sealed class PawnMoveRule : LineMoveRule
    {
        /// <summary>その駒の最初の移動で、前に進める最大のマス数。</summary>
        public const int FirstMoveForwardDistance = 2;

        /// <summary>最初の移動のあとの前と、左右・後ろに進める最大のマス数。</summary>
        public const int StepDistance = 1;

        /// <summary>最初の移動で前に2マス進むときのコスト。仕様の例外で、1マスにつき1 (<see cref="LineMoveRule.CostPerSquare"/>) の2倍にならない。</summary>
        public const int FirstMoveDoubleStepCost = 1;

        /// <summary><see cref="GetDirections"/> の一覧の中の、前の向きの位置。</summary>
        private const int ForwardIndex = 0;

        /// <summary>前が上 (Y が増える向き) の持ち主の、前・左・右・後ろ。</summary>
        private static readonly (int X, int Y)[] UpwardDirections = { (0, 1), (-1, 0), (1, 0), (0, -1) };

        /// <summary>前が下 (Y が減る向き) の持ち主の、前・左・右・後ろ。盤を向かい合って見るので、左右も逆になる。</summary>
        private static readonly (int X, int Y)[] DownwardDirections = { (0, -1), (1, 0), (-1, 0), (0, 1) };

        /// <summary>
        /// 持ち主の前方 (<see cref="PlayerSideExtensions.GetForward"/>) に合わせた、前・左・右・後ろの4方向を返す。
        /// 前方の取り決めを1か所 (PlayerSideExtensions) にしておくため、持ち主を直接比べずに前方の向きで選ぶ。
        /// </summary>
        /// <param name="owner">駒の持ち主。</param>
        /// <returns>向きの一覧。最初が前。</returns>
        protected override (int X, int Y)[] GetDirections(PlayerSide owner)
        {
            return owner.GetForward() == Direction.Up ? UpwardDirections : DownwardDirections;
        }

        /// <summary>前は、まだ一度も動いていなければ2マス、動いたあとは1マス。左右と後ろは1マス。</summary>
        /// <param name="board">盤。駒が一度でも動いたかを読む。</param>
        /// <param name="piece">動かす駒。</param>
        /// <param name="directionIndex">向きの位置。</param>
        /// <returns>進める最大のマス数。</returns>
        protected override int GetMaxDistance(GameBoard board, Piece piece, int directionIndex)
        {
            if (directionIndex == ForwardIndex && !board.HasMoved(piece))
            {
                return FirstMoveForwardDistance;
            }
            return StepDistance;
        }

        /// <summary>前に2マス進むとき (最初の移動でだけ可能) は <see cref="FirstMoveDoubleStepCost"/>。それ以外は1マスにつき1。</summary>
        /// <param name="board">盤。</param>
        /// <param name="piece">動かす駒。</param>
        /// <param name="directionIndex">向きの位置。</param>
        /// <param name="distance">進んだマス数。</param>
        /// <returns>コスト。</returns>
        protected override int GetCost(GameBoard board, Piece piece, int directionIndex, int distance)
        {
            // 2マス進めるのは最初の移動の前方だけなので、前方で2マスなら最初の移動と決まる
            if (directionIndex == ForwardIndex && distance == FirstMoveForwardDistance)
            {
                return FirstMoveDoubleStepCost;
            }
            return base.GetCost(board, piece, directionIndex, distance);
        }
    }
}
