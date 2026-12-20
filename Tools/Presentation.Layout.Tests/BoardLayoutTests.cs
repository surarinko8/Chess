using System;
using Chess.Core.Board;
using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    public class BoardLayoutTests
    {
        [Test]
        public void Standard_1マスの大きさは決定記録0009の125()
        {
            Assert.That(BoardLayout.Standard.SquareSize, Is.EqualTo(1.25f));
        }

        [Test]
        public void GetSquareCenter_原点のマスは原点()
        {
            var center = BoardLayout.Standard.GetSquareCenter(new BoardPosition(0, 0));

            Assert.That(center.X, Is.EqualTo(0f));
            Assert.That(center.Z, Is.EqualTo(0f));
        }

        [TestCase(1, 0, 1.25f, 0f)]
        [TestCase(0, 1, 0f, 1.25f)]
        [TestCase(3, 5, 3.75f, 6.25f)]
        [TestCase(7, 7, 8.75f, 8.75f)]
        public void GetSquareCenter_列はXに行はZに1マスの大きさずつ並ぶ(int x, int y, float expectedX, float expectedZ)
        {
            var center = BoardLayout.Standard.GetSquareCenter(new BoardPosition(x, y));

            Assert.That(center.X, Is.EqualTo(expectedX).Within(1e-5f));
            Assert.That(center.Z, Is.EqualTo(expectedZ).Within(1e-5f));
        }

        [Test]
        public void GetSquareCenter_1マスの大きさを変えるとその間隔で並ぶ()
        {
            var layout = new BoardLayout(2f);

            var center = layout.GetSquareCenter(new BoardPosition(2, 3));

            Assert.That(center.X, Is.EqualTo(4f).Within(1e-5f));
            Assert.That(center.Z, Is.EqualTo(6f).Within(1e-5f));
        }

        [TestCase(0f)]
        [TestCase(-1.25f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void 作成_1マスの大きさが正の有限値でなければ例外(float squareSize)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoardLayout(squareSize));
        }

        [Test]
        public void GetFacingYaw_1PはプラスZ2PはマイナスZを向いて向かい合う()
        {
            Assert.That(BoardLayout.GetFacingYaw(PlayerSide.Player1), Is.EqualTo(0f));
            Assert.That(BoardLayout.GetFacingYaw(PlayerSide.Player2), Is.EqualTo(180f));
        }

        [TestCase(Direction.Up, 0f)]
        [TestCase(Direction.Right, 90f)]
        [TestCase(Direction.Down, 180f)]
        [TestCase(Direction.Left, 270f)]
        public void GetYawOf_向きごとの角度(Direction direction, float expected)
        {
            Assert.That(BoardLayout.GetYawOf(direction), Is.EqualTo(expected));
        }

        [Test]
        public void GetYawOf_定義されていない向きなら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BoardLayout.GetYawOf((Direction)99));
        }

        [Test]
        public void GetPieceModelYaw_正面がマイナスZのモデルを1Pは180度2Pは回さずに置く()
        {
            Assert.That(BoardLayout.PieceModelFrontYaw, Is.EqualTo(180f));
            Assert.That(BoardLayout.GetPieceModelYaw(PlayerSide.Player1), Is.EqualTo(180f));
            Assert.That(BoardLayout.GetPieceModelYaw(PlayerSide.Player2), Is.EqualTo(0f));
        }

        [Test]
        public void GetFacingYaw_定義されていない持ち主なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BoardLayout.GetFacingYaw((PlayerSide)99));
        }

        [Test]
        public void GetPieceModelYaw_定義されていない持ち主なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BoardLayout.GetPieceModelYaw((PlayerSide)99));
        }
    }
}
