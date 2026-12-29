using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 使った駒の前方 N マス目の横一列すべての攻撃範囲 (転がる丸太の「前方2マス目の横一列 (8マス)」、#108、docs/decisions/0020)
    /// 行は駒からの相対 (前方は持ち主によって盤の上下が逆) で、列は盤の幅のすべて 盤の幅は設定で変わるので、使うときの盤から決める
    /// </summary>
    public sealed class ForwardRowRange : AttackRange
    {
        /// <summary>前方へ何マス目の行か 1 以上</summary>
        public int Forward { get; }

        /// <summary>前方へ何マス目の行かを決めて作る</summary>
        /// <param name="forward">前方へのマス数 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="forward"/> が 1 未満のとき</exception>
        public ForwardRowRange(int forward)
        {
            if (forward < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(forward), forward, "マス数は 1 以上");
            }
            Forward = forward;
        }

        /// <summary>前方 N マス目の行のマスを、盤の幅のぶんだけ足す 行が盤の外なら <see cref="AttackRange.GetPositions"/> がすべて除く</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">足す先</param>
        protected override void Collect(CardContext context, List<BoardPosition> results)
        {
            if (!context.Board.TryGetPosition(context.User, out var origin))
            {
                return;
            }
            var row = new RangeOffset(Forward, 0).ToBoard(origin, context.User.Owner).Y;
            for (var x = 0; x < context.Board.Width; x++)
            {
                results.Add(new BoardPosition(x, row));
            }
        }
    }
}
