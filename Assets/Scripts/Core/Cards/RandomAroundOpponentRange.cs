using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 相手の駒を中心とする (2 × radius + 1) 四方の盤の上のマスから、無作為に count マスを選ぶ攻撃範囲 (流れ星、#137、docs/decisions/0030 の 7-A)
    /// 選ぶのに使う乱数は、試合が注入して場面に入れたもの (乱数は注入する決まり) 同じマスを 2 回選ばない
    /// 相手が盤の端にいて一部が盤の外のときは、盤の上のマスだけから選ぶ (ユーザーが確かめた、docs/decisions/0034 盤の上のマスが count より少なければ全部)
    /// 使う前の問い合わせ (<see cref="AttackRange.GetCandidatePositions"/>) は乱数を使わず、選ばれうるマスすべてを返す
    /// </summary>
    public sealed class RandomAroundOpponentRange : AttackRange
    {
        /// <summary>相手からの離れ方の上限 1 以上</summary>
        private readonly int _radius;

        /// <summary>選ぶマスの数 1 以上</summary>
        private readonly int _count;

        /// <summary>範囲の広さと選ぶ数を決めて作る</summary>
        /// <param name="radius">相手からの離れ方の上限 1 以上 (1 なら 3×3)</param>
        /// <param name="count">選ぶマスの数 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="radius"/> か <paramref name="count"/> が 1 未満のとき</exception>
        public RandomAroundOpponentRange(int radius, int count)
        {
            if (radius < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(radius), radius, "離れ方は 1 以上");
            }
            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "選ぶ数は 1 以上");
            }
            _radius = radius;
            _count = count;
        }

        /// <summary>選ばれうるマス (相手を中心とする正方形の盤の上のマス) をすべて足す</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">足す先</param>
        /// <exception cref="InvalidOperationException">相手を持たない場面 (駒と盤だけの場面) のとき</exception>
        protected override void CollectCandidates(CardContext context, List<BoardPosition> results)
        {
            var opponent = context.Opponent ?? throw new InvalidOperationException("この範囲は試合の中の場面 (相手を持つ CardContext) でだけ使える");
            if (!context.Board.TryGetPosition(opponent.Piece, out var center))
            {
                return;
            }
            for (var x = center.X - _radius; x <= center.X + _radius; x++)
            {
                for (var y = center.Y - _radius; y <= center.Y + _radius; y++)
                {
                    var position = new BoardPosition(x, y);
                    if (context.Board.Contains(position))
                    {
                        results.Add(position);
                    }
                }
            }
        }

        /// <summary>選ばれうるマスから、乱数で count マスを選んで残す</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">足す先</param>
        /// <exception cref="InvalidOperationException">相手か乱数を持たない場面のとき</exception>
        protected override void Collect(CardContext context, List<BoardPosition> results)
        {
            var random = context.Random ?? throw new InvalidOperationException("この範囲は試合の中の場面 (乱数を持つ CardContext) でだけ選べる");
            CollectCandidates(context, results);
            var picks = Math.Min(_count, results.Count);
            // 先頭から 1 つずつ、残りの中から選んだものと入れ替える (選んだものが重ならない) 乱数の呼び出しは選ぶ数だけ
            for (var i = 0; i < picks; i++)
            {
                var j = i + random.Next(results.Count - i);
                var picked = results[j];
                results[j] = results[i];
                results[i] = picked;
            }
            results.RemoveRange(picks, results.Count - picks);
        }
    }
}
