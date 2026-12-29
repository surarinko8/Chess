using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 決まった向きにまっすぐ、最大のマス数まで進む形 (鉄の轍の 3 マスまで、攻城塔の 2 マスまで、#109)
    /// 途中のマスに駒がいれば、その手前で止まる (通り抜けられない) 1 マスずつ進むので、移動中のタイミングは入ったマスごとに呼ぶ (docs/decisions/0025)
    /// 向きの前方は持ち主から見た向きで (<see cref="RangeOffset"/>)、1P と 2P で盤の上下が逆になる
    /// </summary>
    public sealed class LineMoveShape : MoveShape
    {
        /// <summary>進める向き (1 マス分のずれ) 並びが候補の並びになり、同じ向きの中は近い順 作った後に変わらない</summary>
        private readonly RangeOffset[] _directions;

        /// <summary>進める最大のマス数 1 以上</summary>
        public int MaxDistance { get; }

        /// <summary>間のマスを 1 マスずつ進む</summary>
        public override bool Jump => false;

        /// <summary>向きと最大のマス数から作る</summary>
        /// <param name="directions">進める向き 前方と右へのずれはそれぞれ -1・0・1 で、両方 0 ではないこと</param>
        /// <param name="maxDistance">進める最大のマス数 1 以上</param>
        /// <exception cref="ArgumentNullException"><paramref name="directions"/> が null のとき</exception>
        /// <exception cref="ArgumentException">向きが 1 マス分のずれでないとき</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistance"/> が 1 未満のとき</exception>
        public LineMoveShape(IEnumerable<RangeOffset> directions, int maxDistance)
        {
            if (directions == null) throw new ArgumentNullException(nameof(directions));
            if (maxDistance < 1) throw new ArgumentOutOfRangeException(nameof(maxDistance), maxDistance, "マス数は 1 以上");
            _directions = new List<RangeOffset>(directions).ToArray();
            foreach (var direction in _directions)
            {
                // 1 マスずつ進むので、向きは縦・横・斜めの隣のマスへのずれに限る
                if (Math.Abs(direction.Forward) > 1 || Math.Abs(direction.Right) > 1 || (direction.Forward == 0 && direction.Right == 0))
                {
                    throw new ArgumentException("向きは縦・横・斜めの隣のマスへのずれにする", nameof(directions));
                }
            }
            MaxDistance = maxDistance;
        }

        /// <summary>向きごとに、盤の端か駒の手前まで (最大のマス数まで) のマスを近い順に足す</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="results">足す先</param>
        protected override void Collect(GameBoard board, Piece piece, BoardPosition from, List<BoardPosition> results)
        {
            for (var i = 0; i < _directions.Length; i++)
            {
                for (var distance = 1; distance <= MaxDistance; distance++)
                {
                    var to = Step(_directions[i], distance).ToBoard(from, piece.Owner);
                    // 盤の外か駒のいるマスに当たったら、その向きは終わり (通り抜けられない)
                    if (!IsFree(board, to))
                    {
                        break;
                    }
                    results.Add(to);
                }
            }
        }

        /// <summary>行き先がどれかの向きの線の上で最大のマス数以内にあり、途中と行き先に駒がいなければ行ける</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="destination">行き先</param>
        /// <returns>行けるなら true</returns>
        protected override bool IsDestination(GameBoard board, Piece piece, BoardPosition from, BoardPosition destination)
        {
            for (var i = 0; i < _directions.Length; i++)
            {
                for (var distance = 1; distance <= MaxDistance; distance++)
                {
                    var to = Step(_directions[i], distance).ToBoard(from, piece.Owner);
                    if (!IsFree(board, to))
                    {
                        break;
                    }
                    if (to == destination)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>向きに distance マス進んだ相対位置</summary>
        /// <param name="direction">1 マス分のずれ</param>
        /// <param name="distance">進むマス数</param>
        /// <returns>相対位置</returns>
        private static RangeOffset Step(RangeOffset direction, int distance)
        {
            return new RangeOffset(direction.Forward * distance, direction.Right * distance);
        }
    }
}
