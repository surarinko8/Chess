using System;
using System.Collections.Generic;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 移動補助カードの行き先の候補の形 (<see cref="MoveShape"/>) を作る (仕様書「カード一覧」の移動補助、#109)
    /// 罠を置くマスと、女王の扇が相手の駒を動かす先の候補にも使う (#134)
    /// 相対の形の前方は持ち主から見た向き (1P と 2P で盤の上下が逆)
    /// 呼ぶたびに新しい形を作るので、カードの定義 (CardCatalog) で 1 度だけ作って使い回す 形は作った後に変わらない
    /// </summary>
    public static class MoveShapes
    {
        /// <summary>斜め前の左右の 1 歩 (右前・左前)</summary>
        private static readonly RangeOffset[] ForwardDiagonals = { new RangeOffset(1, 1), new RangeOffset(1, -1) };

        /// <summary>ナイトの L 字のうち、後ろ (前方と逆の向き) の 4 マス</summary>
        private static readonly RangeOffset[] KnightBackwardOffsets =
        {
            new RangeOffset(-1, 2), new RangeOffset(-1, -2), new RangeOffset(-2, 1), new RangeOffset(-2, -1),
        };

        /// <summary>ナイトの動き (L 字) の 8 マスへ跳ぶ (峠越え、陽動の蹄)</summary>
        /// <returns>形</returns>
        public static MoveShape KnightMoves()
        {
            return new OffsetMoveShape(RangeShapes.KnightOffsets);
        }

        /// <summary>ナイトの動き (L 字) のうち、後ろの 4 マスへ跳ぶ (退き駆け)</summary>
        /// <returns>形</returns>
        public static MoveShape KnightBackward()
        {
            return new OffsetMoveShape(KnightBackwardOffsets);
        }

        /// <summary>上下左右のちょうど distance マス先へ跳ぶ (渡し舟は 2、回廊の曲がり角と祈りの一歩は 1) 間のマスは飛び越える</summary>
        /// <param name="distance">マス数 1 以上</param>
        /// <returns>形</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="distance"/> が 1 未満のとき</exception>
        public static MoveShape Orthogonal(int distance)
        {
            if (distance < 1) throw new ArgumentOutOfRangeException(nameof(distance), distance, "マス数は 1 以上");
            var offsets = new RangeOffset[RangeShapes.Orthogonals.Length];
            for (var i = 0; i < offsets.Length; i++)
            {
                offsets[i] = new RangeOffset(RangeShapes.Orthogonals[i].Forward * distance, RangeShapes.Orthogonals[i].Right * distance);
            }
            return new OffsetMoveShape(offsets);
        }

        /// <summary>斜め 4 方向の隣の 1 マスへ動く (斜めの抜け道)</summary>
        /// <returns>形</returns>
        public static MoveShape DiagonalStep()
        {
            return new OffsetMoveShape(RangeShapes.Diagonals);
        }

        /// <summary>斜め前の左か右の 1 マスへ動く (行軍の太鼓、千鳥足の行軍、踏み越し段)</summary>
        /// <returns>形</returns>
        public static MoveShape ForwardDiagonalStep()
        {
            return new OffsetMoveShape(ForwardDiagonals);
        }

        /// <summary>上下左右のどれか 1 方向へ、まっすぐ maxDistance マスまで進む 途中に駒があればその手前まで (鉄の轍は 3、攻城塔は 2)</summary>
        /// <param name="maxDistance">進める最大のマス数 1 以上</param>
        /// <returns>形</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistance"/> が 1 未満のとき</exception>
        public static MoveShape OrthogonalLine(int maxDistance)
        {
            return new LineMoveShape(RangeShapes.Orthogonals, maxDistance);
        }

        /// <summary>縦・横・斜めの隣の 8 マス (女王の扇が相手の駒を動かす先、#134)</summary>
        /// <returns>形</returns>
        public static MoveShape Neighbors()
        {
            var offsets = new List<RangeOffset>(RangeShapes.Orthogonals);
            offsets.AddRange(RangeShapes.Diagonals);
            return new OffsetMoveShape(offsets);
        }

        /// <summary>
        /// 縦・横・斜めの 8 方向で、駒から distance マス以内のマス (毒の薔薇を置くマス、#134)
        /// 罠を置くのは移動ではないので、途中の駒に遮られない (駒の向こうのマスにも置ける)
        /// </summary>
        /// <param name="distance">各方向へのマス数の上限 1 以上</param>
        /// <returns>形</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="distance"/> が 1 未満のとき</exception>
        public static MoveShape EightDirectionsWithin(int distance)
        {
            if (distance < 1) throw new ArgumentOutOfRangeException(nameof(distance), distance, "マス数は 1 以上");
            var directions = new List<RangeOffset>(RangeShapes.Orthogonals);
            directions.AddRange(RangeShapes.Diagonals);
            var offsets = new List<RangeOffset>();
            foreach (var direction in directions)
            {
                for (var step = 1; step <= distance; step++)
                {
                    offsets.Add(new RangeOffset(direction.Forward * step, direction.Right * step));
                }
            }
            return new OffsetMoveShape(offsets);
        }

        /// <summary>盤の空いているマスのどこへでも動く (王の抜け道)</summary>
        /// <returns>形</returns>
        public static MoveShape AnyFreeSquare()
        {
            return new FreeSquareMoveShape();
        }

        /// <summary>盤の端のマスから、同じ行か列の反対側の端のマスへ動く (山の隧道、#135)</summary>
        /// <returns>形</returns>
        public static MoveShape OppositeEdge()
        {
            return new OppositeEdgeMoveShape();
        }

        /// <summary>持ち主から見て一番手前の行の空いているマスへ動く (退却の鐘、#135)</summary>
        /// <returns>形</returns>
        public static MoveShape HomeRow()
        {
            return new HomeRowMoveShape();
        }

        /// <summary>左右の隣にいる相手の駒の、持ち主から見て 1 マス前へ動く (通りがけの一突き、#135)</summary>
        /// <returns>形</returns>
        public static MoveShape EnPassant()
        {
            return new EnPassantMoveShape();
        }

        /// <summary>相手の駒から離れる向きへ、縦・横・斜めのどれか 1 方向にまっすぐ maxDistance マスまで進む (霧の退きは 2、#135)</summary>
        /// <param name="maxDistance">進める最大のマス数 1 以上</param>
        /// <returns>形</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistance"/> が 1 未満のとき</exception>
        public static MoveShape AwayLine(int maxDistance)
        {
            return new AwayLineMoveShape(maxDistance);
        }
    }
}
