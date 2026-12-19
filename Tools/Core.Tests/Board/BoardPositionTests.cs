using Chess.Core.Board;
using NUnit.Framework;

namespace Chess.Core.Tests.Board
{
    public class BoardPositionTests
    {
        [TestCase(Direction.Up, 2, 4)]
        [TestCase(Direction.Down, 2, 2)]
        [TestCase(Direction.Left, 1, 3)]
        [TestCase(Direction.Right, 3, 3)]
        public void Step_上下左右に1マス進む(Direction direction, int expectedX, int expectedY)
        {
            var start = new BoardPosition(2, 3);

            Assert.That(start.Step(direction), Is.EqualTo(new BoardPosition(expectedX, expectedY)));
        }

        [Test]
        public void StepsTo_斜めの位置は縦横の手数の合計になる()
        {
            var from = new BoardPosition(0, 0);
            var to = new BoardPosition(2, -3);

            Assert.That(from.StepsTo(to), Is.EqualTo(5));
        }

        [Test]
        public void 同じ座標は等しい()
        {
            Assert.That(new BoardPosition(1, 1) == new BoardPosition(1, 1), Is.True);
            Assert.That(new BoardPosition(1, 1) != new BoardPosition(1, 2), Is.True);
        }
    }
}
