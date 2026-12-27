using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Config;
using Chess.Core.Moves;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Turns
{
    public class TurnActionsTests
    {
        private static readonly GameConfig Config = new GameConfig(3, 3, 10, 30, false);

        /// <summary>8×8 の盤。ルークやナイトの移動を確かめるのに使う。</summary>
        private static readonly GameConfig Wide = GameConfig.Standard;

        private static (GameBoard board, TurnCost cost, Piece piece) Setup(int amount, int x = 1, int y = 1)
        {
            return Setup(Config, PieceKind.Pawn, amount, x, y);
        }

        private static (GameBoard board, TurnCost cost, Piece piece) Setup(GameConfig config, PieceKind kind, int amount, int x, int y)
        {
            var board = new GameBoard(config);
            var piece = new Piece(kind, PlayerSide.Player1, config);
            board.Place(piece, new BoardPosition(x, y));
            var cost = new TurnCost(new FixedCostSupply(amount));
            cost.StartTurn(1);
            return (board, cost, piece);
        }

        private static BoardPosition PositionOf(GameBoard board, Piece piece)
        {
            Assert.That(board.TryGetPosition(piece, out var pos), Is.True);
            return pos;
        }

        // ---- 行き先指定の移動 ----

        [Test]
        public void TryMoveTo_進んだマスの数だけコストを払う()
        {
            var (board, cost, rook) = Setup(Wide, PieceKind.Rook, 5, 0, 0);

            Assert.That(TurnActions.TryMoveTo(board, cost, rook, new BoardPosition(0, 3)), Is.True);

            Assert.That(PositionOf(board, rook), Is.EqualTo(new BoardPosition(0, 3)));
            Assert.That(cost.Remaining, Is.EqualTo(2));
        }

        [Test]
        public void TryMoveTo_ナイトは1回につき2払う()
        {
            var (board, cost, knight) = Setup(Wide, PieceKind.Knight, 5, 3, 3);

            Assert.That(TurnActions.TryMoveTo(board, cost, knight, new BoardPosition(4, 5)), Is.True);

            Assert.That(PositionOf(board, knight), Is.EqualTo(new BoardPosition(4, 5)));
            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void TryMoveTo_コストが足りなければ動かず残りも変わらない()
        {
            var (board, cost, rook) = Setup(Wide, PieceKind.Rook, 2, 0, 0);

            Assert.That(TurnActions.TryMoveTo(board, cost, rook, new BoardPosition(0, 3)), Is.False);

            Assert.That(PositionOf(board, rook), Is.EqualTo(new BoardPosition(0, 0)));
            Assert.That(cost.Remaining, Is.EqualTo(2));
        }

        [Test]
        public void TryMoveTo_動ける範囲にないマスへは動かずコストも払わない()
        {
            var (board, cost, rook) = Setup(Wide, PieceKind.Rook, 5, 0, 0);

            Assert.That(TurnActions.TryMoveTo(board, cost, rook, new BoardPosition(1, 1)), Is.False);

            Assert.That(PositionOf(board, rook), Is.EqualTo(new BoardPosition(0, 0)));
            Assert.That(cost.Remaining, Is.EqualTo(5));
        }

        [Test]
        public void TryMoveTo_途中に駒がいるとその先へは動かずコストも払わない()
        {
            var (board, cost, rook) = Setup(Wide, PieceKind.Rook, 5, 0, 0);
            board.Place(new Piece(PieceKind.King, PlayerSide.Player2, Wide), new BoardPosition(0, 2));

            Assert.That(TurnActions.TryMoveTo(board, cost, rook, new BoardPosition(0, 3)), Is.False);

            Assert.That(PositionOf(board, rook), Is.EqualTo(new BoardPosition(0, 0)));
            Assert.That(cost.Remaining, Is.EqualTo(5));
        }

        [Test]
        public void TryMoveTo_引数がnullなら例外()
        {
            var (board, cost, piece) = Setup(3);

            Assert.Throws<ArgumentNullException>(() => TurnActions.TryMoveTo(null, cost, piece, default));
            Assert.Throws<ArgumentNullException>(() => TurnActions.TryMoveTo(board, null, piece, default));
            Assert.Throws<ArgumentNullException>(() => TurnActions.TryMoveTo(board, cost, null, default));
        }

        [Test]
        public void TryMoveTo_盤上にない駒は例外()
        {
            var (board, cost, _) = Setup(3);

            Assert.Throws<ArgumentException>(() =>
                TurnActions.TryMoveTo(board, cost, new Piece(PieceKind.Pawn, PlayerSide.Player1, Config), new BoardPosition(0, 0)));
        }

        // ---- 向き指定の移動 (新しい規則の1マスの移動) ----

        [Test]
        public void TryMove_成功すると駒が動き1コスト減る()
        {
            var (board, cost, piece) = Setup(3);

            var ok = TurnActions.TryMove(board, cost, piece, Direction.Up);

            Assert.That(ok, Is.True);
            Assert.That(PositionOf(board, piece), Is.EqualTo(new BoardPosition(1, 2)));
            Assert.That(cost.Remaining, Is.EqualTo(2));
        }

        [Test]
        public void TryMove_コストが足りなければ動かず残りも変わらない()
        {
            var (board, cost, piece) = Setup(0);

            var ok = TurnActions.TryMove(board, cost, piece, Direction.Up);

            Assert.That(ok, Is.False);
            Assert.That(PositionOf(board, piece), Is.EqualTo(new BoardPosition(1, 1)));
            Assert.That(cost.Remaining, Is.EqualTo(0));
        }

        [Test]
        public void TryMove_盤の外へは動けずコストも払わない()
        {
            var (board, cost, piece) = Setup(3, 0, 0);

            var ok = TurnActions.TryMove(board, cost, piece, Direction.Down);

            Assert.That(ok, Is.False);
            Assert.That(PositionOf(board, piece), Is.EqualTo(new BoardPosition(0, 0)));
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
            Assert.That(PositionOf(board, piece), Is.EqualTo(new BoardPosition(1, 1)));
            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void TryMove_その駒の規則で1マス先へ行けなければ動かない()
        {
            // ナイトは上下左右の隣へは動けない (L 字だけ)
            var (board, cost, knight) = Setup(Wide, PieceKind.Knight, 5, 3, 3);

            Assert.That(TurnActions.TryMove(board, cost, knight, Direction.Up), Is.False);

            Assert.That(PositionOf(board, knight), Is.EqualTo(new BoardPosition(3, 3)));
            Assert.That(cost.Remaining, Is.EqualTo(5));
        }

        [Test]
        public void TryMove_引数がnullなら例外()
        {
            var (board, cost, piece) = Setup(3);

            Assert.Throws<ArgumentNullException>(() => TurnActions.TryMove(null, cost, piece, Direction.Up));
            Assert.Throws<ArgumentNullException>(() => TurnActions.TryMove(board, null, piece, Direction.Up));
            Assert.Throws<ArgumentNullException>(() => TurnActions.TryMove(board, cost, null, Direction.Up));
        }

        // ---- 払える行き先の一覧 ----

        [Test]
        public void GetAffordableMoveOptions_残りで払える行き先だけを書く()
        {
            var (board, cost, rook) = Setup(Wide, PieceKind.Rook, 2, 0, 0);
            var results = new List<MoveOption>();

            TurnActions.GetAffordableMoveOptions(board, cost, rook, results);

            Assert.That(results, Is.EquivalentTo(new[]
            {
                new MoveOption(new BoardPosition(0, 1), 1), new MoveOption(new BoardPosition(0, 2), 2),
                new MoveOption(new BoardPosition(1, 0), 1), new MoveOption(new BoardPosition(2, 0), 2),
            }));
        }

        [Test]
        public void GetAffordableMoveOptions_コストが足りれば規則の一覧と同じ並び()
        {
            var (board, cost, queen) = Setup(Wide, PieceKind.Queen, 100, 3, 3);
            var expected = new List<MoveOption>();
            MoveRules.For(PieceKind.Queen).GetMoveOptions(board, queen, expected);
            var results = new List<MoveOption>();

            TurnActions.GetAffordableMoveOptions(board, cost, queen, results);

            Assert.That(results, Is.EqualTo(expected));
        }

        [Test]
        public void GetAffordableMoveOptions_コストが足りなければ空()
        {
            var (board, cost, knight) = Setup(Wide, PieceKind.Knight, 1, 3, 3);
            var results = new List<MoveOption> { new MoveOption(new BoardPosition(0, 0), 1) };

            TurnActions.GetAffordableMoveOptions(board, cost, knight, results);

            Assert.That(results, Is.Empty);
        }

        [Test]
        public void GetAffordableMoveOptions_nullなら例外()
        {
            var (board, cost, piece) = Setup(1);
            var buffer = new List<MoveOption>();
            Assert.Throws<ArgumentNullException>(() => TurnActions.GetAffordableMoveOptions(board, cost, piece, null));
            Assert.Throws<ArgumentNullException>(() => TurnActions.GetAffordableMoveOptions(null, cost, piece, buffer));
            Assert.Throws<ArgumentNullException>(() => TurnActions.GetAffordableMoveOptions(board, null, piece, buffer));
            Assert.Throws<ArgumentNullException>(() => TurnActions.GetAffordableMoveOptions(board, cost, null, buffer));
        }
    }
}
