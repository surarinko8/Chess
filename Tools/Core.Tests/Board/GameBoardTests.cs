using System;
using Chess.Core.Board;
using Chess.Core.Config;
using NUnit.Framework;

namespace Chess.Core.Tests.Board
{
    public class GameBoardTests
    {
        private static GameBoard CreateBoard() => new GameBoard(new GameConfig(5, 4, 10, 30, false));

        [Test]
        public void 作成_GameConfigの幅と高さの盤になる()
        {
            var board = CreateBoard();

            Assert.That(board.Width, Is.EqualTo(5));
            Assert.That(board.Height, Is.EqualTo(4));
        }

        [Test]
        public void 作成_設定がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => new GameBoard(null));
        }

        [TestCase(0, 0, true)]
        [TestCase(4, 3, true)]
        [TestCase(2, 2, true)]
        [TestCase(-1, 0, false)]
        [TestCase(0, -1, false)]
        [TestCase(5, 0, false)]
        [TestCase(0, 4, false)]
        public void Contains_盤の範囲内かを判定する(int x, int y, bool expected)
        {
            Assert.That(CreateBoard().Contains(new BoardPosition(x, y)), Is.EqualTo(expected));
        }

        [Test]
        public void Place_置いた駒の位置を取得できる()
        {
            var board = CreateBoard();
            board.Place(1, new BoardPosition(2, 2));

            Assert.That(board.TryGetPosition(1, out var pos), Is.True);
            Assert.That(pos, Is.EqualTo(new BoardPosition(2, 2)));
        }

        [Test]
        public void TryGetPosition_置いていない駒はfalse()
        {
            Assert.That(CreateBoard().TryGetPosition(9, out _), Is.False);
        }

        [Test]
        public void Place_盤の外には置けない()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateBoard().Place(1, new BoardPosition(5, 0)));
        }

        [Test]
        public void Place_同じ駒を2回置くと例外()
        {
            var board = CreateBoard();
            board.Place(1, new BoardPosition(0, 0));

            Assert.Throws<ArgumentException>(() => board.Place(1, new BoardPosition(1, 1)));
        }

        [Test]
        public void Place_駒のいるマスには置けない()
        {
            var board = CreateBoard();
            board.Place(1, new BoardPosition(0, 0));

            Assert.Throws<ArgumentException>(() => board.Place(2, new BoardPosition(0, 0)));
        }

        [TestCase(Direction.Up, 2, 3)]
        [TestCase(Direction.Down, 2, 1)]
        [TestCase(Direction.Left, 1, 2)]
        [TestCase(Direction.Right, 3, 2)]
        public void TryMove_上下左右に1マス移動できる(Direction direction, int expectedX, int expectedY)
        {
            var board = CreateBoard();
            board.Place(1, new BoardPosition(2, 2));

            Assert.That(board.TryMove(1, direction), Is.True);
            board.TryGetPosition(1, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(expectedX, expectedY)));
        }

        [TestCase(0, 0, Direction.Left)]
        [TestCase(0, 0, Direction.Down)]
        [TestCase(4, 3, Direction.Right)]
        [TestCase(4, 3, Direction.Up)]
        public void TryMove_盤の外へは失敗し位置は変わらない(int x, int y, Direction direction)
        {
            var board = CreateBoard();
            var start = new BoardPosition(x, y);
            board.Place(1, start);

            Assert.That(board.TryMove(1, direction), Is.False);
            board.TryGetPosition(1, out var pos);
            Assert.That(pos, Is.EqualTo(start));
        }

        [Test]
        public void TryMove_駒のいるマスへは失敗し位置は変わらない()
        {
            var board = CreateBoard();
            board.Place(1, new BoardPosition(0, 0));
            board.Place(2, new BoardPosition(1, 0));

            Assert.That(board.TryMove(1, Direction.Right), Is.False);
            board.TryGetPosition(1, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(0, 0)));
        }

        [Test]
        public void TryMove_置いていない駒は例外()
        {
            Assert.Throws<ArgumentException>(() => CreateBoard().TryMove(9, Direction.Up));
        }
    }
}
