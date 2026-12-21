using System;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Config;
using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>初期配置の操作の状態 (<see cref="PlacementController"/>) のテスト (Issue #54)。</summary>
    public class PlacementControllerTests
    {
        private GameConfig config;
        private GameBoard board;
        private Piece first;
        private Piece second;
        private PlacementController controller;

        [SetUp]
        public void SetUp()
        {
            config = GameConfig.Standard;
            board = new GameBoard(config);
            first = new Piece(PieceKind.Knight, PlayerSide.Player1, config);
            second = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            controller = new PlacementController(board, new[] { first, second });
        }

        [Test]
        public void 最初は先頭の駒の持ち主が置く番で完了していない()
        {
            Assert.That(controller.IsComplete, Is.False);
            Assert.That(controller.CurrentPiece, Is.SameAs(first));
            Assert.That(controller.CurrentPlayer, Is.EqualTo(PlayerSide.Player1));
        }

        [Test]
        public void 置けるマスは自分の手前の列の全マス()
        {
            Assert.That(controller.PlaceablePositions.Count, Is.EqualTo(config.BoardWidth));
            Assert.That(controller.PlaceablePositions.All(p => p.Y == 0), Is.True);
        }

        [Test]
        public void 手前の列のマスを選ぶと駒が置かれ次の人の番になる()
        {
            var result = controller.SelectSquare(new BoardPosition(3, 0));

            Assert.That(result, Is.EqualTo(PlacementResult.Placed));
            Assert.That(board.TryGetPosition(first, out BoardPosition at), Is.True);
            Assert.That(at, Is.EqualTo(new BoardPosition(3, 0)));
            Assert.That(controller.CurrentPiece, Is.SameAs(second));
            Assert.That(controller.PlaceablePositions.All(p => p.Y == config.BoardHeight - 1), Is.True);
        }

        [Test]
        public void 最後の駒を置くと完了する()
        {
            controller.SelectSquare(new BoardPosition(3, 0));
            var result = controller.SelectSquare(new BoardPosition(4, config.BoardHeight - 1));

            Assert.That(result, Is.EqualTo(PlacementResult.Completed));
            Assert.That(controller.IsComplete, Is.True);
            Assert.That(controller.CurrentPiece, Is.Null);
            Assert.That(controller.PlaceablePositions, Is.Empty);
        }

        [Test]
        public void 手前の列の外のマスを選んでも置かれず盤は変わらない()
        {
            var result = controller.SelectSquare(new BoardPosition(3, 1));

            Assert.That(result, Is.EqualTo(PlacementResult.Rejected));
            Assert.That(board.Pieces.Count, Is.EqualTo(0));
            Assert.That(controller.CurrentPiece, Is.SameAs(first));
        }

        [Test]
        public void 相手の手前の列を選んでも置かれない()
        {
            var result = controller.SelectSquare(new BoardPosition(3, config.BoardHeight - 1));

            Assert.That(result, Is.EqualTo(PlacementResult.Rejected));
            Assert.That(board.Pieces.Count, Is.EqualTo(0));
        }

        [Test]
        public void 盤の外のマスを選んでも置かれない()
        {
            Assert.That(controller.SelectSquare(new BoardPosition(-1, 0)), Is.EqualTo(PlacementResult.Rejected));
            Assert.That(controller.SelectSquare(new BoardPosition(config.BoardWidth, 0)), Is.EqualTo(PlacementResult.Rejected));
            Assert.That(board.Pieces.Count, Is.EqualTo(0));
        }

        [Test]
        public void 駒がいるマスを選んでも置かれず番も進まない()
        {
            // 同じ列に両者の駒を置く小さい盤で、駒のいるマスを選ぶ
            var small = new GameConfig(3, 1, 10, 15, false);
            var smallBoard = new GameBoard(small);
            var a = new Piece(PieceKind.Pawn, PlayerSide.Player1, small);
            var b = new Piece(PieceKind.Pawn, PlayerSide.Player2, small);
            var c = new PlacementController(smallBoard, new[] { a, b });
            c.SelectSquare(new BoardPosition(1, 0));

            var result = c.SelectSquare(new BoardPosition(1, 0));

            Assert.That(result, Is.EqualTo(PlacementResult.Rejected));
            Assert.That(smallBoard.Pieces.Count, Is.EqualTo(1));
            Assert.That(c.CurrentPiece, Is.SameAs(b));
            Assert.That(c.PlaceablePositions.Any(p => p.X == 1), Is.False);
        }

        [Test]
        public void 完了後に選んでも何も起きない()
        {
            controller.SelectSquare(new BoardPosition(0, 0));
            controller.SelectSquare(new BoardPosition(0, config.BoardHeight - 1));

            var result = controller.SelectSquare(new BoardPosition(1, 0));

            Assert.That(result, Is.EqualTo(PlacementResult.Ignored));
            Assert.That(board.Pieces.Count, Is.EqualTo(2));
        }

        [Test]
        public void 駒の一覧が空なら最初から完了している()
        {
            var c = new PlacementController(board, new Piece[0]);

            Assert.That(c.IsComplete, Is.True);
            Assert.That(c.SelectSquare(new BoardPosition(0, 0)), Is.EqualTo(PlacementResult.Ignored));
        }

        [Test]
        public void 盤か駒の一覧がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => new PlacementController(null, new[] { first }));
            Assert.Throws<ArgumentNullException>(() => new PlacementController(board, null));
        }

        [Test]
        public void 盤の外が選ばれても状態は変わらない()
        {
            controller.OnSelectionCleared();

            Assert.That(controller.CurrentPiece, Is.SameAs(first));
        }
    }
}
