using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 使った駒の持ち主から見て奥の半分 (相手側の行) すべての攻撃範囲 (大軍の号令の「相手側の4行、32マス」、#108、docs/decisions/0020)
    /// 駒の位置にはよらず、持ち主の前方 (<see cref="PlayerSideExtensions.GetForward"/>) の向きで上下が決まる
    /// 盤の広さは設定で変わるので、使うときの盤の高さの半分の行数を、相手側の端から数える 奇数の高さでは真ん中の行は入らない (仕様の盤は 8×8)
    /// </summary>
    public sealed class FarHalfRange : AttackRange
    {
        /// <summary>奥の半分の行のマスを、盤の幅のぶんだけ足す</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">足す先</param>
        protected override void Collect(CardContext context, List<BoardPosition> results)
        {
            var height = context.Board.Height;
            var rows = height / 2;
            // 前方が上向き (1P) なら上の端から、下向き (2P) なら下の端から数える
            var minY = context.User.Owner.GetForward() == Direction.Up ? height - rows : 0;
            for (var y = minY; y < minY + rows; y++)
            {
                for (var x = 0; x < context.Board.Width; x++)
                {
                    results.Add(new BoardPosition(x, y));
                }
            }
        }
    }
}
