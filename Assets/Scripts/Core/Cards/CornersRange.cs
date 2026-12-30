using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 盤の四隅の size×size のマスすべての攻撃範囲 (四隅のつむじの「盤の四隅の 2×2 のマス (16 マス)」、#137、docs/decisions/0020)
    /// 駒の位置や持ち主によらない 盤の広さは設定で変わるので、使うときの盤の幅と高さから隅を決める
    /// </summary>
    public sealed class CornersRange : AttackRange
    {
        /// <summary>隅の一辺のマス数 1 以上</summary>
        private readonly int _size;

        /// <summary>隅の一辺のマス数を決めて作る</summary>
        /// <param name="size">隅の一辺のマス数 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> が 1 未満のとき</exception>
        public CornersRange(int size)
        {
            if (size < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(size), size, "隅の一辺は 1 マス以上");
            }
            _size = size;
        }

        /// <summary>四隅のマスを足す</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">足す先</param>
        protected override void Collect(CardContext context, List<BoardPosition> results)
        {
            var board = context.Board;
            for (var x = 0; x < board.Width; x++)
            {
                // 盤が狭くて隅どうしが重なっても、1 マスを 2 回足さないよう、マスごとに隅かを見る
                if (x >= _size && x < board.Width - _size)
                {
                    continue;
                }
                for (var y = 0; y < board.Height; y++)
                {
                    if (y < _size || y >= board.Height - _size)
                    {
                        results.Add(new BoardPosition(x, y));
                    }
                }
            }
        }
    }
}
