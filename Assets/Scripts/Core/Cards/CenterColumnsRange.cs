using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 盤の中央の縦 2 列すべての攻撃範囲 (投石機の「盤の中央の縦2列 (16マス)」、#108、docs/decisions/0020)
    /// 駒の位置や持ち主によらない 盤の広さは設定で変わるので、使うときの盤の幅から列を決める
    /// 仕様の盤は 8×8 (幅は偶数) で、そのとき X が 3 と 4 の列になる 奇数の幅は仕様にないので考えていない (中央から半マスずれる)
    /// </summary>
    public sealed class CenterColumnsRange : AttackRange
    {
        /// <summary>中央の 2 列のマスを、盤の高さのぶんだけ足す</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">足す先</param>
        protected override void Collect(CardContext context, List<BoardPosition> results)
        {
            var left = (context.Board.Width - 2) / 2;
            for (var x = left; x < left + 2; x++)
            {
                for (var y = 0; y < context.Board.Height; y++)
                {
                    results.Add(new BoardPosition(x, y));
                }
            }
        }
    }
}
