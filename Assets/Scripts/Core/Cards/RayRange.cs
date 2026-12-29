using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 使った駒から決まった向きへ、盤の端までまっすぐ伸ばす攻撃範囲 (前方の縦一列、斜め 4 方向など、#108、docs/decisions/0020)
    /// 向きは駒から見た相対の 1 歩 (<see cref="RangeOffset"/>) で表すので、前方は持ち主によって盤の上下が逆になる
    /// 盤の広さは設定で変わるので、マス数を決めずに盤の外に出るまで進める 駒は範囲を遮らない
    /// </summary>
    public sealed class RayRange : AttackRange
    {
        /// <summary>伸ばす向き (1 歩ぶんの相対位置) 作った後に変わらない</summary>
        private readonly RangeOffset[] _directions;

        /// <summary>伸ばす向きの一覧から範囲を作る</summary>
        /// <param name="directions">1 歩ぶんの相対位置 (前方なら (1, 0)、右前の斜めなら (1, 1))</param>
        /// <exception cref="ArgumentNullException"><paramref name="directions"/> が null のとき</exception>
        /// <exception cref="ArgumentException">向きが 1 つもないとき、(0, 0) が入っているとき</exception>
        public RayRange(IEnumerable<RangeOffset> directions)
        {
            if (directions == null) throw new ArgumentNullException(nameof(directions));
            var copied = new List<RangeOffset>(directions);
            if (copied.Count == 0)
            {
                throw new ArgumentException("向きが 1 つもない", nameof(directions));
            }
            foreach (var direction in copied)
            {
                // (0, 0) は進まないので、盤の外に出ずに止まらなくなる
                if (direction.Forward == 0 && direction.Right == 0)
                {
                    throw new ArgumentException("進まない向き (0, 0) が入っている", nameof(directions));
                }
            }
            _directions = copied.ToArray();
        }

        /// <summary>駒のマスから向きごとに、盤の外に出る手前まで 1 歩ずつ足す 駒が盤上にないときは何も足さない</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">足す先</param>
        protected override void Collect(CardContext context, List<BoardPosition> results)
        {
            if (!context.Board.TryGetPosition(context.User, out var origin))
            {
                return;
            }
            var owner = context.User.Owner;
            foreach (var direction in _directions)
            {
                for (var step = 1; ; step++)
                {
                    var position = new RangeOffset(direction.Forward * step, direction.Right * step).ToBoard(origin, owner);
                    if (!context.Board.Contains(position))
                    {
                        break;
                    }
                    results.Add(position);
                }
            }
        }
    }
}
