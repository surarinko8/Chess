using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 決まった向きの中から 1 方向を選び、使った駒からその向きへ盤の端まで伸ばす攻撃範囲 (鎖の一閃の「縦・横・斜めのどれか 1 方向を選び」、#120)
    /// 方向は移動補助カードの行き先と同じ口 (<see cref="CardContext.Destination"/>) で受け取る 候補は向きごとの駒の隣のマス (盤の上にあるもの) で、
    /// 選んだマスへの向きに伸ばす (ユーザーの判断、docs/decisions/0032) 「方向の一覧」は「方向ごとの候補のマス」で表す
    /// マスを選ぶ前の場面 (行き先なし) では範囲は空になる 駒は範囲を遮らない
    /// </summary>
    public sealed class ChosenDirectionRange : AttackRange
    {
        /// <summary>選べる向き (駒から見た 1 歩ぶんの相対位置) 作った後に変わらない</summary>
        private readonly RangeOffset[] _directions;

        /// <summary>選べる向きの一覧から範囲を作る</summary>
        /// <param name="directions">1 歩ぶんの相対位置 縦・横・斜めの 1 歩 (前後と左右がそれぞれ -1 から 1) だけ</param>
        /// <exception cref="ArgumentNullException"><paramref name="directions"/> が null のとき</exception>
        /// <exception cref="ArgumentException">向きが 1 つもないとき、1 歩でない向き ((0, 0) や 2 マス以上) が入っているとき</exception>
        public ChosenDirectionRange(IEnumerable<RangeOffset> directions)
        {
            if (directions == null) throw new ArgumentNullException(nameof(directions));
            var copied = new List<RangeOffset>(directions);
            if (copied.Count == 0)
            {
                throw new ArgumentException("向きが 1 つもない", nameof(directions));
            }
            foreach (var direction in copied)
            {
                // 候補のマスは向きごとの隣のマスなので、1 歩でない向きは選んだマスから向きを決め直せない
                if (Math.Abs(direction.Forward) > 1 || Math.Abs(direction.Right) > 1 || (direction.Forward == 0 && direction.Right == 0))
                {
                    throw new ArgumentException("縦・横・斜めの 1 歩でない向きが入っている", nameof(directions));
                }
            }
            _directions = copied.ToArray();
        }

        /// <summary>選んだマスで向きを決めるので true</summary>
        public override bool UsesDestination => true;

        /// <summary>向きごとの駒の隣のマスのうち、盤の上にあるものを書く 駒が盤上にないときは空</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        public override void GetDestinations(CardContext context, List<BoardPosition> results)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (results == null) throw new ArgumentNullException(nameof(results));
            results.Clear();
            if (!context.Board.TryGetPosition(context.User, out var origin))
            {
                return;
            }
            // 隣が盤の外の向きは、伸ばしても盤の上のマスがないので候補にしない
            foreach (var direction in _directions)
            {
                var square = direction.ToBoard(origin, context.User.Owner);
                if (context.Board.Contains(square))
                {
                    results.Add(square);
                }
            }
        }

        /// <summary>マスが、向きごとの駒の隣のマス (盤の上) のどれかかを返す 一覧を作らずに確かめる</summary>
        /// <param name="context">使う場面</param>
        /// <param name="position">調べるマス</param>
        /// <returns>候補なら true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        public override bool IsDestination(CardContext context, BoardPosition position)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (!context.Board.Contains(position) || !context.Board.TryGetPosition(context.User, out var origin))
            {
                return false;
            }
            foreach (var direction in _directions)
            {
                if (direction.ToBoard(origin, context.User.Owner).Equals(position))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>選んだマスが候補なら、駒からその向きへ盤の外に出る手前まで 1 歩ずつ足す 選んでいない・候補でないときは何も足さない</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">足す先</param>
        protected override void Collect(CardContext context, List<BoardPosition> results)
        {
            if (!context.Destination.HasValue || !IsDestination(context, context.Destination.Value))
            {
                return;
            }
            context.Board.TryGetPosition(context.User, out var origin);
            // 候補は駒の隣のマスなので、駒からの差がそのまま盤の上の 1 歩になる
            var stepX = context.Destination.Value.X - origin.X;
            var stepY = context.Destination.Value.Y - origin.Y;
            for (var position = context.Destination.Value; context.Board.Contains(position);
                 position = new BoardPosition(position.X + stepX, position.Y + stepY))
            {
                results.Add(position);
            }
        }
    }
}
