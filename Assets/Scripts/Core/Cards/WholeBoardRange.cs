using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 盤のすべてのマスの攻撃範囲 (祝祭の花火の「盤のすべてのマス」、#108、docs/decisions/0020)
    /// 盤の広さは設定で変わるので、使うときの盤の幅と高さからマスを並べる
    /// </summary>
    public sealed class WholeBoardRange : AttackRange
    {
        /// <summary>盤のすべてのマスを足す</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">足す先</param>
        protected override void Collect(CardContext context, List<BoardPosition> results)
        {
            for (var y = 0; y < context.Board.Height; y++)
            {
                for (var x = 0; x < context.Board.Width; x++)
                {
                    results.Add(new BoardPosition(x, y));
                }
            }
        }
    }
}
