using System;
using System.Collections.Generic;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 攻撃カードの範囲のうち、駒の動きに沿った形を作る (仕様書「カードの種類」の「駒の動き方に沿った範囲」、#108、docs/decisions/0020)
    /// 駒からの相対で決まったマス数の形は <see cref="RelativeRange"/>、盤の端まで伸ばす形は <see cref="RayRange"/>、
    /// 盤の広さで決まる形はそれぞれの範囲のクラスで作る 相対の形の前方は持ち主から見た向き (1P と 2P で盤の上下が逆)
    /// 呼ぶたびに新しい範囲を作るので、カードの定義 (CardCatalog) で 1 度だけ作って使い回す 範囲は作った後に変わらない
    /// </summary>
    public static class RangeShapes
    {
        /// <summary>ナイトの動き (L 字) の 8 マス</summary>
        /// <returns>範囲</returns>
        public static AttackRange KnightMoves()
        {
            return new RelativeRange(KnightOffsets);
        }

        /// <summary>ナイトの動きのうち前寄りの 4 マス (前方へ 2・左右へ 1 の 2 マスと、前方へ 1・左右へ 2 の 2 マス)</summary>
        /// <returns>範囲</returns>
        public static AttackRange KnightForward()
        {
            return new RelativeRange(new[]
            {
                new RangeOffset(2, 1), new RangeOffset(2, -1), new RangeOffset(1, 2), new RangeOffset(1, -2),
            });
        }

        /// <summary>前方へ distance マス先の 1 マス</summary>
        /// <param name="distance">前方へのマス数 1 以上</param>
        /// <returns>範囲</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="distance"/> が 1 未満のとき</exception>
        public static AttackRange ForwardSquare(int distance)
        {
            RequirePositive(distance, nameof(distance));
            return new RelativeRange(new[] { new RangeOffset(distance, 0) });
        }

        /// <summary>前方の縦一列 (盤の端まで)</summary>
        /// <returns>範囲</returns>
        public static AttackRange ForwardLine()
        {
            return new RayRange(new[] { new RangeOffset(1, 0) });
        }

        /// <summary>斜め 4 方向のマスすべて (盤の端まで)</summary>
        /// <returns>範囲</returns>
        public static AttackRange DiagonalLines()
        {
            return new RayRange(Diagonals);
        }

        /// <summary>上下左右のマスすべて (盤の端まで)</summary>
        /// <returns>範囲</returns>
        public static AttackRange OrthogonalLines()
        {
            return new RayRange(Orthogonals);
        }

        /// <summary>上下左右の隣の 4 マス (攻城塔の「進んだ先で上下左右の隣」、#109)</summary>
        /// <returns>範囲</returns>
        public static AttackRange OrthogonalNeighbors()
        {
            return new RelativeRange(Orthogonals);
        }

        /// <summary>
        /// カードで移動する前にいたマスのまわり 8 マス (陽動の蹄、#109) 移動の部品が場面に書いた「移動する前にいたマス」(<see cref="CardContext.MoveOrigin"/>) を中心にする
        /// 移動の部品より後ろに並べる (docs/decisions/0026 の 1-A)
        /// </summary>
        /// <returns>範囲</returns>
        public static AttackRange AroundMoveOrigin()
        {
            var offsets = new List<RangeOffset>(Orthogonals);
            offsets.AddRange(Diagonals);
            return new MoveOriginRange(offsets);
        }

        /// <summary>斜め隣の 4 マス</summary>
        /// <returns>範囲</returns>
        public static AttackRange DiagonalNeighbors()
        {
            return new RelativeRange(Diagonals);
        }

        /// <summary>左右へ distance マスずつ (2 × distance マス)</summary>
        /// <param name="distance">左右それぞれへのマス数 1 以上</param>
        /// <returns>範囲</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="distance"/> が 1 未満のとき</exception>
        public static AttackRange Sideways(int distance)
        {
            RequirePositive(distance, nameof(distance));
            return new RelativeRange(Along(new[] { new RangeOffset(0, 1), new RangeOffset(0, -1) }, distance));
        }

        /// <summary>縦・横・斜めの 8 方向へ distance マスずつ (8 × distance マス)</summary>
        /// <param name="distance">各方向へのマス数 1 以上</param>
        /// <returns>範囲</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="distance"/> が 1 未満のとき</exception>
        public static AttackRange EightDirections(int distance)
        {
            RequirePositive(distance, nameof(distance));
            var directions = new List<RangeOffset>(Orthogonals);
            directions.AddRange(Diagonals);
            return new RelativeRange(Along(directions, distance));
        }

        /// <summary>縦・横・斜めの 8 方向のマスすべて (盤の端まで、浪費の報い・足音の代償、#120)</summary>
        /// <returns>範囲</returns>
        public static AttackRange EightDirectionLines()
        {
            return new RayRange(EightSteps());
        }

        /// <summary>
        /// 縦・横・斜めのどれか 1 方向を選び、盤の端まで (鎖の一閃、#120) 方向は候補のマス (向きごとの駒の隣) から選ぶ (docs/decisions/0032)
        /// </summary>
        /// <returns>範囲</returns>
        public static AttackRange ChosenEightDirectionLine()
        {
            return new ChosenDirectionRange(EightSteps());
        }

        /// <summary>縦・横・斜めの 8 方向の 1 歩 上下左右のあとに斜めを並べる (候補のマスの並びもこの順になる)</summary>
        /// <returns>1 歩ぶんの相対位置の一覧</returns>
        private static List<RangeOffset> EightSteps()
        {
            var steps = new List<RangeOffset>(Orthogonals);
            steps.AddRange(Diagonals);
            return steps;
        }

        /// <summary>縦・横・斜めの 8 方向の、ちょうど distance マス目の 8 マス (霧の刃は 2、#120) 手前のマスは含めない</summary>
        /// <param name="distance">各方向へのマス数 1 以上</param>
        /// <returns>範囲</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="distance"/> が 1 未満のとき</exception>
        public static AttackRange EightDirectionsAt(int distance)
        {
            RequirePositive(distance, nameof(distance));
            var offsets = new List<RangeOffset>();
            foreach (var direction in EightSteps())
            {
                offsets.Add(new RangeOffset(direction.Forward * distance, direction.Right * distance));
            }
            return new RelativeRange(offsets);
        }

        /// <summary>斜め 4 方向へ distance マスずつ (4 × distance マス、祈りの数珠は 2、#120)</summary>
        /// <param name="distance">各方向へのマス数 1 以上</param>
        /// <returns>範囲</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="distance"/> が 1 未満のとき</exception>
        public static AttackRange DiagonalSquares(int distance)
        {
            RequirePositive(distance, nameof(distance));
            return new RelativeRange(Along(Diagonals, distance));
        }

        /// <summary>前方 1 マスの横 3 マス (前方・右前・左前、行軍の刻み目、#120)</summary>
        /// <returns>範囲</returns>
        public static AttackRange ForwardThree()
        {
            return new RelativeRange(new[] { new RangeOffset(1, -1), new RangeOffset(1, 0), new RangeOffset(1, 1) });
        }

        /// <summary>駒から radius マス離れた輪 (駒を中心とする一辺 2 × radius + 1 の正方形の外周) radius が 2 なら 5×5 の外側の 16 マス</summary>
        /// <param name="radius">駒からの離れ方 1 以上</param>
        /// <returns>範囲</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="radius"/> が 1 未満のとき</exception>
        public static AttackRange Ring(int radius)
        {
            RequirePositive(radius, nameof(radius));
            var offsets = new List<RangeOffset>();
            for (var forward = -radius; forward <= radius; forward++)
            {
                for (var right = -radius; right <= radius; right++)
                {
                    // 前方か右のどちらかの離れ方がちょうど radius のマスが外周になる
                    if (Math.Max(Math.Abs(forward), Math.Abs(right)) == radius)
                    {
                        offsets.Add(new RangeOffset(forward, right));
                    }
                }
            }
            return new RelativeRange(offsets);
        }

        /// <summary>駒を中心とする一辺 2 × radius + 1 の正方形から、駒のマスを除いたもの radius が 2 なら 5×5 の 24 マス</summary>
        /// <param name="radius">駒からの離れ方の上限 1 以上</param>
        /// <returns>範囲</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="radius"/> が 1 未満のとき</exception>
        public static AttackRange SquareAround(int radius)
        {
            RequirePositive(radius, nameof(radius));
            var offsets = new List<RangeOffset>();
            for (var forward = -radius; forward <= radius; forward++)
            {
                for (var right = -radius; right <= radius; right++)
                {
                    if (forward != 0 || right != 0)
                    {
                        offsets.Add(new RangeOffset(forward, right));
                    }
                }
            }
            return new RelativeRange(offsets);
        }

        /// <summary>
        /// 卍の形の 12 マス (風車への突撃) 上下左右へ 2 マスずつの 8 マスと、その先で反時計回りに 1 マス曲がった 4 マス
        /// (前方 2 マス目の左、右 2 マス目の前、後方 2 マス目の右、左 2 マス目の後ろ)
        /// </summary>
        /// <returns>範囲</returns>
        public static AttackRange Pinwheel()
        {
            var offsets = new List<RangeOffset>(Along(Orthogonals, 2))
            {
                new RangeOffset(2, -1), new RangeOffset(1, 2), new RangeOffset(-2, 1), new RangeOffset(-1, -2),
            };
            return new RelativeRange(offsets);
        }

        /// <summary>前方 forward マス目の横一列すべて</summary>
        /// <param name="forward">前方へのマス数 1 以上</param>
        /// <returns>範囲</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="forward"/> が 1 未満のとき</exception>
        public static AttackRange ForwardRow(int forward)
        {
            return new ForwardRowRange(forward);
        }

        /// <summary>盤の中央の縦 2 列</summary>
        /// <returns>範囲</returns>
        public static AttackRange CenterColumns()
        {
            return new CenterColumnsRange();
        }

        /// <summary>盤の四隅の size×size のマス (四隅のつむじ) size が 2 なら 16 マス</summary>
        /// <param name="size">隅の一辺のマス数 1 以上</param>
        /// <returns>範囲</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> が 1 未満のとき</exception>
        public static AttackRange Corners(int size)
        {
            return new CornersRange(size);
        }

        /// <summary>相手の駒を中心とする (2 × radius + 1) 四方の盤の上のマスから、無作為に count マス (流れ星) radius が 1、count が 3 なら 3×3 から 3 マス</summary>
        /// <param name="radius">相手からの離れ方の上限 1 以上</param>
        /// <param name="count">選ぶマスの数 1 以上</param>
        /// <returns>範囲</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="radius"/> か <paramref name="count"/> が 1 未満のとき</exception>
        public static AttackRange RandomAroundOpponent(int radius, int count)
        {
            return new RandomAroundOpponentRange(radius, count);
        }

        /// <summary>持ち主から見て奥の半分 (相手側の行)</summary>
        /// <returns>範囲</returns>
        public static AttackRange FarHalf()
        {
            return new FarHalfRange();
        }

        /// <summary>盤のすべてのマス</summary>
        /// <returns>範囲</returns>
        public static AttackRange WholeBoard()
        {
            return new WholeBoardRange();
        }

        /// <summary>ナイトの動き (L 字) の 8 マスへの相対位置 前寄りから順に並べる 移動補助カードの形 (<see cref="MoveShapes"/>) も使う</summary>
        internal static readonly RangeOffset[] KnightOffsets =
        {
            new RangeOffset(2, 1), new RangeOffset(2, -1), new RangeOffset(1, 2), new RangeOffset(1, -2),
            new RangeOffset(-1, 2), new RangeOffset(-1, -2), new RangeOffset(-2, 1), new RangeOffset(-2, -1),
        };

        /// <summary>上下左右の 1 歩 (前方・後方・右・左) 移動補助カードの形 (<see cref="MoveShapes"/>) も使う</summary>
        internal static readonly RangeOffset[] Orthogonals =
        {
            new RangeOffset(1, 0), new RangeOffset(-1, 0), new RangeOffset(0, 1), new RangeOffset(0, -1),
        };

        /// <summary>斜めの 1 歩 (右前・左前・右後ろ・左後ろ) 移動補助カードの形 (<see cref="MoveShapes"/>) も使う</summary>
        internal static readonly RangeOffset[] Diagonals =
        {
            new RangeOffset(1, 1), new RangeOffset(1, -1), new RangeOffset(-1, 1), new RangeOffset(-1, -1),
        };

        /// <summary>向きごとに 1 から distance 歩までの相対位置を並べる</summary>
        /// <param name="directions">1 歩ぶんの向き</param>
        /// <param name="distance">歩数の上限</param>
        /// <returns>相対位置の一覧</returns>
        private static List<RangeOffset> Along(IEnumerable<RangeOffset> directions, int distance)
        {
            var offsets = new List<RangeOffset>();
            foreach (var direction in directions)
            {
                for (var step = 1; step <= distance; step++)
                {
                    offsets.Add(new RangeOffset(direction.Forward * step, direction.Right * step));
                }
            }
            return offsets;
        }

        /// <summary>マス数が 1 以上かを確かめる</summary>
        /// <param name="value">マス数</param>
        /// <param name="name">引数の名前</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> が 1 未満のとき</exception>
        private static void RequirePositive(int value, string name)
        {
            if (value < 1)
            {
                throw new ArgumentOutOfRangeException(name, value, "マス数は 1 以上");
            }
        }
    }
}
