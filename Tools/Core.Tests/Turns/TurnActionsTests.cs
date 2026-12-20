using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Config;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Turns
{
    public class TurnActionsTests
    {
        private static readonly GameConfig Config = new GameConfig(3, 3, 10, 30, false);

        private static (GameBoard board, TurnCost cost, Piece piece) Setup(int amount, int x = 1, int y = 1)
        {
            var board = new GameBoard(Config);
            var piece = new Piece(PieceKind.Pawn, PlayerSide.Player1, Config);
            board.Place(piece, new BoardPosition(x, y));
            var cost = new TurnCost(new FixedCostSupply(amount));
            cost.StartTurn(1);
            return (board, cost, piece);
        }

        [Test]
        public void TryMove_成功すると駒が動き1コスト減る()
        {
            var (board, cost, piece) = Setup(3);

            var ok = TurnActions.TryMove(board, cost, piece, Direction.Up);

            Assert.That(ok, Is.True);
            board.TryGetPosition(piece, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(1, 2)));
            Assert.That(cost.Remaining, Is.EqualTo(3 - TurnActions.MoveCost));
        }

        [Test]
        public void MoveCost_仕様どおり1()
        {
            Assert.That(TurnActions.MoveCost, Is.EqualTo(1));
        }

        [Test]
        public void TryMove_コストが足りなければ動かず残りも変わらない()
        {
            var (board, cost, piece) = Setup(0);

            var ok = TurnActions.TryMove(board, cost, piece, Direction.Up);

            Assert.That(ok, Is.False);
            board.TryGetPosition(piece, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(1, 1)));
            Assert.That(cost.Remaining, Is.EqualTo(0));
        }

        [Test]
        public void TryMove_盤の外へは動けずコストも払わない()
        {
            var (board, cost, piece) = Setup(3, 0, 0);

            var ok = TurnActions.TryMove(board, cost, piece, Direction.Down);

            Assert.That(ok, Is.False);
            board.TryGetPosition(piece, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(0, 0)));
            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void TryMove_駒のいるマスへは動けずコストも払わない()
        {
            var (board, cost, piece) = Setup(3);
            var other = new Piece(PieceKind.Rook, PlayerSide.Player2, Config);
            board.Place(other, new BoardPosition(1, 2));

            var ok = TurnActions.TryMove(board, cost, piece, Direction.Up);

            Assert.That(ok, Is.False);
            board.TryGetPosition(piece, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(1, 1)));
            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void TryMove_引数がnullなら例外()
        {
            var (board, cost, piece) = Setup(3);

            Assert.Throws<ArgumentNullException>(() => TurnActions.TryMove(null, cost, piece, Direction.Up));
            Assert.Throws<ArgumentNullException>(() => TurnActions.TryMove(board, null, piece, Direction.Up));
            Assert.Throws<ArgumentNullException>(() => TurnActions.TryMove(board, cost, null, Direction.Up));
        }

        [Test]
        public void GetMovablePositions_コストが足りれば盤の一覧と同じ()
        {
            var (board, cost, piece) = Setup(TurnActions.MoveCost);
            var results = new List<BoardPosition>();
            var expected = new List<BoardPosition>();
            board.GetMovablePositions(piece, expected);

            TurnActions.GetMovablePositions(board, cost, piece, results);

            Assert.That(results, Is.EqualTo(expected));
            Assert.That(results, Has.Count.EqualTo(4));
        }

        [Test]
        public void GetMovablePositions_コストが足りなければ空()
        {
            var (board, cost, piece) = Setup(TurnActions.MoveCost);
            TurnActions.TryMove(board, cost, piece, Direction.Up);
            var results = new List<BoardPosition> { new BoardPosition(0, 0) };

            TurnActions.GetMovablePositions(board, cost, piece, results);

            Assert.That(results, Is.Empty);
        }

        [Test]
        public void GetMovablePositions_バッファの前の中身を消してから書く()
        {
            var (board, cost, piece) = Setup(TurnActions.MoveCost);
            var results = new List<BoardPosition>();

            TurnActions.GetMovablePositions(board, cost, piece, results);
            TurnActions.GetMovablePositions(board, cost, piece, results);

            Assert.That(results, Has.Count.EqualTo(4));
        }

        [Test]
        public void GetMovablePositions_nullなら例外()
        {
            var (board, cost, piece) = Setup(1);
            var buffer = new List<BoardPosition>();
            Assert.Throws<ArgumentNullException>(() => TurnActions.GetMovablePositions(board, cost, piece, null));
            Assert.Throws<ArgumentNullException>(() => TurnActions.GetMovablePositions(null, cost, piece, buffer));
            Assert.Throws<ArgumentNullException>(() => TurnActions.GetMovablePositions(board, null, piece, buffer));
            Assert.Throws<ArgumentNullException>(() => TurnActions.GetMovablePositions(board, cost, null, buffer));
        }
    }
}
