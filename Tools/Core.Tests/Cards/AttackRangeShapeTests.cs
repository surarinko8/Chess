using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Pieces;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// 駒の動きに沿った攻撃範囲の形 (RangeShapes と、盤の端まで・横一列・盤の広さで決まる範囲) のテスト (#108、docs/decisions/0020)
    /// 1P の前方は盤の Y が増える向き、2P は減る向き 右は前方に向かって右なので、2P では盤の X が減る向きになる
    /// </summary>
    public class AttackRangeShapeTests
    {
        /// <summary>8×8 の標準の設定</summary>
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>駒を 1 つ置いた盤の、その駒の場面を作る</summary>
        private static CardContext ContextAt(PlayerSide owner, int x, int y, GameConfig config = null)
        {
            config ??= Config;
            var board = new GameBoard(config);
            var piece = new Piece(PieceKind.Pawn, owner, config);
            board.Place(piece, new BoardPosition(x, y));
            return new CardContext(piece, board);
        }

        /// <summary>範囲のマスを求める 前の中身が残らないことも確かめられるよう、余計なマスを入れたバッファに書く</summary>
        private static List<BoardPosition> Positions(AttackRange range, CardContext context)
        {
            var results = new List<BoardPosition> { new BoardPosition(99, 99) };
            range.GetPositions(context, results);
            return results;
        }

        /// <summary>(x, y) の組の並びからマスの一覧を作る</summary>
        private static BoardPosition[] P(params (int X, int Y)[] squares)
        {
            var positions = new BoardPosition[squares.Length];
            for (int i = 0; i < squares.Length; i++)
            {
                positions[i] = new BoardPosition(squares[i].X, squares[i].Y);
            }
            return positions;
        }

        /// <summary>x と y の範囲 (両端を含む) のマスすべて</summary>
        private static List<BoardPosition> Rect(int minX, int maxX, int minY, int maxY)
        {
            var positions = new List<BoardPosition>();
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    positions.Add(new BoardPosition(x, y));
                }
            }
            return positions;
        }

        // ---- ナイトの L 字 ----

        [Test]
        public void L字_ナイトの動きの8マス()
        {
            var expected = P((5, 4), (5, 2), (1, 4), (1, 2), (4, 5), (2, 5), (4, 1), (2, 1));

            Assert.That(Positions(RangeShapes.KnightMoves(), ContextAt(PlayerSide.Player1, 3, 3)), Is.EquivalentTo(expected));
            Assert.That(Positions(RangeShapes.KnightMoves(), ContextAt(PlayerSide.Player2, 3, 3)), Is.EquivalentTo(expected));
        }

        [Test]
        public void L字の前寄り_1Pは盤の上向きの4マス()
        {
            // 前方へ 2・左右へ 1 の 2 マスと、前方へ 1・左右へ 2 の 2 マス
            Assert.That(Positions(RangeShapes.KnightForward(), ContextAt(PlayerSide.Player1, 3, 3)),
                Is.EquivalentTo(P((2, 5), (4, 5), (1, 4), (5, 4))));
        }

        [Test]
        public void L字の前寄り_2Pは盤の下向きの4マス()
        {
            Assert.That(Positions(RangeShapes.KnightForward(), ContextAt(PlayerSide.Player2, 3, 4)),
                Is.EquivalentTo(P((2, 2), (4, 2), (1, 3), (5, 3))));
        }

        [Test]
        public void L字_盤の角では盤の中の2マスだけ()
        {
            Assert.That(Positions(RangeShapes.KnightMoves(), ContextAt(PlayerSide.Player1, 0, 0)),
                Is.EquivalentTo(P((1, 2), (2, 1))));
        }

        // ---- 前方 ----

        [Test]
        public void 前方Nマス先_1Pは上_2Pは下の1マス()
        {
            Assert.That(Positions(RangeShapes.ForwardSquare(2), ContextAt(PlayerSide.Player1, 3, 3)), Is.EqualTo(P((3, 5))));
            Assert.That(Positions(RangeShapes.ForwardSquare(2), ContextAt(PlayerSide.Player2, 3, 4)), Is.EqualTo(P((3, 2))));
        }

        [Test]
        public void 前方Nマス先_盤の外なら範囲は空()
        {
            Assert.That(Positions(RangeShapes.ForwardSquare(2), ContextAt(PlayerSide.Player1, 3, 6)), Is.Empty);
        }

        [Test]
        public void 前方の縦一列_1Pは上へ盤の端まで()
        {
            Assert.That(Positions(RangeShapes.ForwardLine(), ContextAt(PlayerSide.Player1, 3, 3)),
                Is.EquivalentTo(P((3, 4), (3, 5), (3, 6), (3, 7))));
        }

        [Test]
        public void 前方の縦一列_2Pは下へ盤の端まで()
        {
            Assert.That(Positions(RangeShapes.ForwardLine(), ContextAt(PlayerSide.Player2, 3, 4)),
                Is.EquivalentTo(P((3, 3), (3, 2), (3, 1), (3, 0))));
        }

        [Test]
        public void 前方の縦一列_前の端にいれば範囲は空()
        {
            Assert.That(Positions(RangeShapes.ForwardLine(), ContextAt(PlayerSide.Player2, 3, 0)), Is.Empty);
        }

        // ---- 斜め ----

        [Test]
        public void 斜め4方向_盤の端までのマスすべて()
        {
            var expected = P((4, 4), (5, 5), (6, 6), (7, 7), (2, 4), (1, 5), (0, 6), (4, 2), (5, 1), (6, 0), (2, 2), (1, 1), (0, 0));

            Assert.That(Positions(RangeShapes.DiagonalLines(), ContextAt(PlayerSide.Player1, 3, 3)), Is.EquivalentTo(expected));
            Assert.That(Positions(RangeShapes.DiagonalLines(), ContextAt(PlayerSide.Player2, 3, 3)), Is.EquivalentTo(expected));
        }

        [Test]
        public void 斜め4方向_盤の角では1方向だけ()
        {
            Assert.That(Positions(RangeShapes.DiagonalLines(), ContextAt(PlayerSide.Player1, 0, 0)),
                Is.EquivalentTo(P((1, 1), (2, 2), (3, 3), (4, 4), (5, 5), (6, 6), (7, 7))));
        }

        [Test]
        public void 斜め隣_4マス()
        {
            Assert.That(Positions(RangeShapes.DiagonalNeighbors(), ContextAt(PlayerSide.Player1, 3, 3)),
                Is.EquivalentTo(P((2, 2), (4, 2), (2, 4), (4, 4))));
        }

        [Test]
        public void 斜め隣_盤の端では盤の中の2マスだけ()
        {
            Assert.That(Positions(RangeShapes.DiagonalNeighbors(), ContextAt(PlayerSide.Player2, 7, 3)),
                Is.EquivalentTo(P((6, 2), (6, 4))));
        }

        // ---- 左右・8 方向 ----

        [Test]
        public void 左右へNマスずつ()
        {
            Assert.That(Positions(RangeShapes.Sideways(2), ContextAt(PlayerSide.Player1, 3, 3)),
                Is.EquivalentTo(P((1, 3), (2, 3), (4, 3), (5, 3))));
        }

        [Test]
        public void 左右へNマスずつ_盤の端では片側だけ()
        {
            Assert.That(Positions(RangeShapes.Sideways(2), ContextAt(PlayerSide.Player2, 0, 5)),
                Is.EquivalentTo(P((1, 5), (2, 5))));
        }

        [Test]
        public void 縦横斜めの8方向へNマスずつ()
        {
            var expected = P(
                (3, 4), (3, 2), (2, 3), (4, 3), (4, 4), (2, 4), (4, 2), (2, 2),
                (3, 5), (3, 1), (1, 3), (5, 3), (5, 5), (1, 5), (5, 1), (1, 1));

            Assert.That(Positions(RangeShapes.EightDirections(2), ContextAt(PlayerSide.Player1, 3, 3)), Is.EquivalentTo(expected));
        }

        [Test]
        public void 上下左右へ盤の端まで()
        {
            // 火矢の雨の範囲
            var expected = P((3, 4), (3, 5), (3, 6), (3, 7), (3, 2), (3, 1), (3, 0), (2, 3), (1, 3), (0, 3), (4, 3), (5, 3), (6, 3), (7, 3));

            Assert.That(Positions(RangeShapes.OrthogonalLines(), ContextAt(PlayerSide.Player1, 3, 3)), Is.EquivalentTo(expected));
        }

        // ---- 輪・正方形・卍 ----

        [Test]
        public void 輪_2マス離れた5かける5の外側16マス()
        {
            var expected = new List<BoardPosition>();
            foreach (var p in Rect(1, 5, 1, 5))
            {
                if (Math.Max(Math.Abs(p.X - 3), Math.Abs(p.Y - 3)) == 2)
                {
                    expected.Add(p);
                }
            }

            var actual = Positions(RangeShapes.Ring(2), ContextAt(PlayerSide.Player1, 3, 3));

            Assert.That(actual, Has.Count.EqualTo(16));
            Assert.That(actual, Is.EquivalentTo(expected));
        }

        [Test]
        public void 輪_盤の角では盤の中の5マスだけ()
        {
            Assert.That(Positions(RangeShapes.Ring(2), ContextAt(PlayerSide.Player2, 7, 7)),
                Is.EquivalentTo(P((5, 5), (6, 5), (7, 5), (5, 6), (5, 7))));
        }

        [Test]
        public void 中心の5かける5_自分のマスを除く24マス()
        {
            var expected = Rect(1, 5, 1, 5);
            expected.Remove(new BoardPosition(3, 3));

            var actual = Positions(RangeShapes.SquareAround(2), ContextAt(PlayerSide.Player1, 3, 3));

            Assert.That(actual, Has.Count.EqualTo(24));
            Assert.That(actual, Is.EquivalentTo(expected));
        }

        [Test]
        public void 卍の形_1Pから見て反時計回りに曲がった12マス()
        {
            // 上下左右へ 2 マスずつの 8 マスと、前方 2 マス目の左・右 2 マス目の前・後方 2 マス目の右・左 2 マス目の後ろ
            var expected = P(
                (3, 4), (3, 5), (3, 2), (3, 1), (4, 3), (5, 3), (2, 3), (1, 3),
                (2, 5), (5, 4), (4, 1), (1, 2));

            Assert.That(Positions(RangeShapes.Pinwheel(), ContextAt(PlayerSide.Player1, 3, 3)), Is.EquivalentTo(expected));
        }

        [Test]
        public void 卍の形_2Pでは盤の上で180度回った12マス()
        {
            var expected = P(
                (4, 3), (4, 2), (4, 5), (4, 6), (3, 4), (2, 4), (5, 4), (6, 4),
                (5, 2), (2, 3), (3, 6), (6, 5));

            Assert.That(Positions(RangeShapes.Pinwheel(), ContextAt(PlayerSide.Player2, 4, 4)), Is.EquivalentTo(expected));
        }

        // ---- 横一列 ----

        [Test]
        public void 前方2マス目の横一列_1Pは上の行の8マス()
        {
            Assert.That(Positions(RangeShapes.ForwardRow(2), ContextAt(PlayerSide.Player1, 3, 3)), Is.EquivalentTo(Rect(0, 7, 5, 5)));
        }

        [Test]
        public void 前方2マス目の横一列_2Pは下の行の8マス()
        {
            Assert.That(Positions(RangeShapes.ForwardRow(2), ContextAt(PlayerSide.Player2, 3, 4)), Is.EquivalentTo(Rect(0, 7, 2, 2)));
        }

        [Test]
        public void 前方2マス目の横一列_行が盤の外なら範囲は空()
        {
            Assert.That(Positions(RangeShapes.ForwardRow(2), ContextAt(PlayerSide.Player1, 3, 6)), Is.Empty);
        }

        // ---- 盤の広さで決まる範囲 ----

        [Test]
        public void 中央の縦2列_駒の位置や持ち主によらず16マス()
        {
            var expected = Rect(3, 4, 0, 7);

            Assert.That(Positions(RangeShapes.CenterColumns(), ContextAt(PlayerSide.Player1, 0, 0)), Is.EquivalentTo(expected));
            Assert.That(Positions(RangeShapes.CenterColumns(), ContextAt(PlayerSide.Player2, 6, 7)), Is.EquivalentTo(expected));
        }

        [Test]
        public void 中央の縦2列_盤の幅から決まる()
        {
            var config = new GameConfig(6, 6, 20, 15, false);

            Assert.That(Positions(RangeShapes.CenterColumns(), ContextAt(PlayerSide.Player1, 0, 0, config)), Is.EquivalentTo(Rect(2, 3, 0, 5)));
        }

        [Test]
        public void 奥の半分_1Pは相手側の上4行の32マス()
        {
            var actual = Positions(RangeShapes.FarHalf(), ContextAt(PlayerSide.Player1, 3, 0));

            Assert.That(actual, Has.Count.EqualTo(32));
            Assert.That(actual, Is.EquivalentTo(Rect(0, 7, 4, 7)));
        }

        [Test]
        public void 奥の半分_2Pは相手側の下4行の32マス()
        {
            Assert.That(Positions(RangeShapes.FarHalf(), ContextAt(PlayerSide.Player2, 3, 7)), Is.EquivalentTo(Rect(0, 7, 0, 3)));
        }

        [Test]
        public void 奥の半分_駒の位置によらず盤の高さから決まる()
        {
            var config = new GameConfig(6, 6, 20, 15, false);

            Assert.That(Positions(RangeShapes.FarHalf(), ContextAt(PlayerSide.Player1, 2, 5, config)), Is.EquivalentTo(Rect(0, 5, 3, 5)));
        }

        [Test]
        public void 盤のすべて_64マス()
        {
            var actual = Positions(RangeShapes.WholeBoard(), ContextAt(PlayerSide.Player2, 1, 1));

            Assert.That(actual, Has.Count.EqualTo(64));
            Assert.That(actual, Is.EquivalentTo(Rect(0, 7, 0, 7)));
        }

        // ---- 引数 ----

        [Test]
        public void マス数が1未満なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeShapes.ForwardSquare(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeShapes.Sideways(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeShapes.EightDirections(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeShapes.Ring(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeShapes.SquareAround(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeShapes.ForwardRow(0));
        }

        [Test]
        public void 盤の端まで伸ばす範囲の向きがnullか空か0なら例外()
        {
            Assert.Throws<ArgumentNullException>(() => new RayRange(null));
            Assert.Throws<ArgumentException>(() => new RayRange(new RangeOffset[0]));
            Assert.Throws<ArgumentException>(() => new RayRange(new[] { new RangeOffset(0, 0) }));
        }

        [Test]
        public void 駒が盤上にいなければ駒からの範囲は空()
        {
            var board = new GameBoard(Config);
            var context = new CardContext(new Piece(PieceKind.Pawn, PlayerSide.Player1, Config), board);

            Assert.That(Positions(RangeShapes.ForwardLine(), context), Is.Empty);
            Assert.That(Positions(RangeShapes.ForwardRow(1), context), Is.Empty);
        }
    }
}
