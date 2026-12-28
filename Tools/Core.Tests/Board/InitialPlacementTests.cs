using Chess.Core.Board;
using Chess.Core.Config;
using Chess.Core.Pieces;
using NUnit.Framework;

namespace Chess.Core.Tests.Board
{
    public class InitialPlacementTests
    {
        private static readonly GameConfig Config = new GameConfig(5, 4, 10, 30, false);

        private static Piece CreatePiece(PlayerSide owner) => new Piece(PieceKind.Pawn, owner, Config);

        [Test]
        public void GetHomeRow_Player1は0行目_Player2は盤の高さ減1行目()
        {
            Assert.That(PlayerSide.Player1.GetHomeRow(Config), Is.EqualTo(0));
            Assert.That(PlayerSide.Player2.GetHomeRow(Config), Is.EqualTo(3));
        }

        [Test]
        public void GetForward_Player1は上_Player2は下()
        {
            Assert.That(PlayerSide.Player1.GetForward(), Is.EqualTo(Direction.Up));
            Assert.That(PlayerSide.Player2.GetForward(), Is.EqualTo(Direction.Down));
        }

        [Test]
        public void Opponent_Player1の相手はPlayer2_Player2の相手はPlayer1()
        {
            Assert.That(PlayerSide.Player1.Opponent(), Is.EqualTo(PlayerSide.Player2));
            Assert.That(PlayerSide.Player2.Opponent(), Is.EqualTo(PlayerSide.Player1));
        }

        [Test]
        public void TryPlaceInitial_自分の手前の列に置ける()
        {
            var board = new GameBoard(Config);
            var p1 = CreatePiece(PlayerSide.Player1);
            var p2 = CreatePiece(PlayerSide.Player2);

            Assert.That(board.TryPlaceInitial(p1, 2), Is.True);
            Assert.That(board.TryPlaceInitial(p2, 4), Is.True);

            board.TryGetPosition(p1, out var pos1);
            board.TryGetPosition(p2, out var pos2);
            Assert.That(pos1, Is.EqualTo(new BoardPosition(2, 0)));
            Assert.That(pos2, Is.EqualTo(new BoardPosition(4, 3)));
        }

        [TestCase(-1)]
        [TestCase(5)]
        public void TryPlaceInitial_列の外のXには置けず盤は変わらない(int x)
        {
            var board = new GameBoard(Config);
            var piece = CreatePiece(PlayerSide.Player1);

            Assert.That(board.TryPlaceInitial(piece, x), Is.False);
            Assert.That(board.TryGetPosition(piece, out _), Is.False);
        }

        [Test]
        public void TryPlaceInitial_駒がいるマスには置けず盤は変わらない()
        {
            var board = new GameBoard(Config);
            var first = CreatePiece(PlayerSide.Player1);
            var second = CreatePiece(PlayerSide.Player1);
            board.TryPlaceInitial(first, 1);

            Assert.That(board.TryPlaceInitial(second, 1), Is.False);
            Assert.That(board.TryGetPosition(second, out _), Is.False);
            board.TryGetPieceAt(new BoardPosition(1, 0), out var at);
            Assert.That(at, Is.SameAs(first));
        }

        [Test]
        public void TryPlaceInitial_既に盤上の駒は置き直せず位置も変わらない()
        {
            var board = new GameBoard(Config);
            var piece = CreatePiece(PlayerSide.Player1);
            board.TryPlaceInitial(piece, 1);

            Assert.That(board.TryPlaceInitial(piece, 2), Is.False);
            board.TryGetPosition(piece, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(1, 0)));
        }

        [TestCase(-1)]
        [TestCase(5)]
        public void TryPlaceInitial_Player2も列の外のXには置けず盤は変わらない(int x)
        {
            var board = new GameBoard(Config);
            var piece = CreatePiece(PlayerSide.Player2);

            Assert.That(board.TryPlaceInitial(piece, x), Is.False);
            Assert.That(board.TryGetPosition(piece, out _), Is.False);
        }

        [Test]
        public void TryPlaceInitial_Player2の手前の列で駒がいるマスには置けない()
        {
            var board = new GameBoard(Config);
            var first = CreatePiece(PlayerSide.Player2);
            var second = CreatePiece(PlayerSide.Player2);
            board.TryPlaceInitial(first, 3);

            Assert.That(board.TryPlaceInitial(second, 3), Is.False);
            Assert.That(board.TryGetPosition(second, out _), Is.False);
            board.TryGetPieceAt(new BoardPosition(3, 3), out var at);
            Assert.That(at, Is.SameAs(first));
        }

        [TestCase(PlayerSide.Player1, 0, 0)]
        [TestCase(PlayerSide.Player1, 4, 0)]
        [TestCase(PlayerSide.Player2, 0, 3)]
        [TestCase(PlayerSide.Player2, 4, 3)]
        public void TryPlaceInitial_列の両端のXにも置ける(PlayerSide side, int x, int y)
        {
            var board = new GameBoard(Config);
            var piece = CreatePiece(side);

            Assert.That(board.TryPlaceInitial(piece, x), Is.True);
            board.TryGetPosition(piece, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(x, y)));
        }
    }
}
