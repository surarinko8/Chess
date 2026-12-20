using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Config;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>移動モードの状態遷移 (<see cref="MoveController"/>) のテスト (Issue #25)。</summary>
    public class MoveControllerTests
    {
        private GameConfig config;
        private GameBoard board;
        private TurnCost cost;
        private Piece mine;
        private Piece enemy;
        private MoveController controller;

        [SetUp]
        public void SetUp()
        {
            config = GameConfig.Standard;
            board = new GameBoard(config);
            mine = new Piece(PieceKind.Knight, PlayerSide.Player1, config);
            enemy = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            board.Place(mine, new BoardPosition(3, 0));
            board.Place(enemy, new BoardPosition(4, 0));
            cost = new TurnCost(new FixedCostSupply(2));
            cost.StartTurn(1);
            controller = new MoveController(board, cost, PlayerSide.Player1);
        }

        [Test]
        public void 最初は移動モードではない()
        {
            Assert.That(controller.IsMoveMode, Is.False);
            Assert.That(controller.SelectedPiece, Is.Null);
            Assert.That(controller.MovablePositions, Is.Empty);
        }

        [Test]
        public void 自分の駒を選ぶと移動モードに入り移動先は盤の外と敵の駒を含まない()
        {
            var result = controller.SelectSquare(new BoardPosition(3, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.EnteredMoveMode));
            Assert.That(controller.IsMoveMode, Is.True);
            Assert.That(controller.SelectedPiece, Is.SameAs(mine));
            Assert.That(controller.SelectedPosition, Is.EqualTo(new BoardPosition(3, 0)));
            // (3,-1) は盤の外、(4,0) は敵の駒
            Assert.That(controller.MovablePositions.ToArray(),
                Is.EquivalentTo(new[] { new BoardPosition(3, 1), new BoardPosition(2, 0) }));
        }

        [Test]
        public void 移動先は盤の一覧と同じ()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            var expected = new List<BoardPosition>();
            TurnActions.GetMovablePositions(board, cost, mine, expected);
            Assert.That(controller.MovablePositions.ToArray(), Is.EqualTo(expected.ToArray()));
        }

        [Test]
        public void 移動先のマスを選ぶと移動してコストを払い移動モードを抜ける()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            var result = controller.SelectSquare(new BoardPosition(3, 1));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Moved));
            Assert.That(board.TryGetPosition(mine, out var position), Is.True);
            Assert.That(position, Is.EqualTo(new BoardPosition(3, 1)));
            Assert.That(cost.Remaining, Is.EqualTo(2 - TurnActions.MoveCost));
            Assert.That(controller.IsMoveMode, Is.False);
            Assert.That(controller.MovablePositions, Is.Empty);
        }

        [Test]
        public void 左へも移動できる()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            controller.SelectSquare(new BoardPosition(2, 0));

            board.TryGetPosition(mine, out var position);
            Assert.That(position, Is.EqualTo(new BoardPosition(2, 0)));
        }

        [Test]
        public void 同じ駒をもう一度選ぶと移動モードを抜けて動かない()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            var result = controller.SelectSquare(new BoardPosition(3, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Cancelled));
            Assert.That(controller.IsMoveMode, Is.False);
            Assert.That(cost.Remaining, Is.EqualTo(2));
        }

        [Test]
        public void 移動先でも駒でもないマスを選ぶと移動モードを抜けて動かない()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            var result = controller.SelectSquare(new BoardPosition(6, 6));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Cancelled));
            Assert.That(controller.IsMoveMode, Is.False);
            board.TryGetPosition(mine, out var position);
            Assert.That(position, Is.EqualTo(new BoardPosition(3, 0)));
        }

        [Test]
        public void 敵の駒のマスを選ぶと移動モードを抜けて動かない()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            var result = controller.SelectSquare(new BoardPosition(4, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Cancelled));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void Cancelを呼ぶと移動モードを抜ける()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            controller.Cancel();

            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モード中に駒が外から動かされたら古い移動先を選んでも誤ったマスへ動かない()
        {
            controller.SelectSquare(new BoardPosition(3, 0));
            board.TryMove(mine, Direction.Up); // (3,0) → (3,1)。選んだときの位置が古くなる

            // 古い位置 (3,0) から見て左の (2,0) を選ぶ。今の位置 (3,1) から左の (2,1) へ動いてはいけない
            var result = controller.SelectSquare(new BoardPosition(2, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Cancelled));
            board.TryGetPosition(mine, out var position);
            Assert.That(position, Is.EqualTo(new BoardPosition(3, 1)));
            Assert.That(cost.Remaining, Is.EqualTo(2));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モード中にコストを使い切ったら移動先を選んでも移動しない()
        {
            controller.SelectSquare(new BoardPosition(3, 0));
            cost.TryPay(2);

            var result = controller.SelectSquare(new BoardPosition(3, 1));

            Assert.That(result, Is.Not.EqualTo(SquareSelectionResult.Moved));
            board.TryGetPosition(mine, out var position);
            Assert.That(position, Is.EqualTo(new BoardPosition(3, 0)));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モード中に動けない自分の駒へ切り替えるとNoDestinationで移動モードを抜ける()
        {
            var corner = new Piece(PieceKind.Pawn, PlayerSide.Player1, config);
            board.Place(corner, new BoardPosition(0, 7));
            board.Place(new Piece(PieceKind.Pawn, PlayerSide.Player2, config), new BoardPosition(1, 7));
            board.Place(new Piece(PieceKind.Pawn, PlayerSide.Player2, config), new BoardPosition(0, 6));
            controller.SelectSquare(new BoardPosition(3, 0));

            var result = controller.SelectSquare(new BoardPosition(0, 7));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.NoDestination));
            Assert.That(controller.IsMoveMode, Is.False);
            Assert.That(controller.SelectedPiece, Is.Null);
        }

        [Test]
        public void 移動モード中にコスト不足で別の自分の駒へ切り替えるとInsufficientCostで移動モードを抜ける()
        {
            var other = new Piece(PieceKind.Pawn, PlayerSide.Player1, config);
            board.Place(other, new BoardPosition(0, 5));
            controller.SelectSquare(new BoardPosition(3, 0));
            cost.TryPay(2);

            var result = controller.SelectSquare(new BoardPosition(0, 5));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.InsufficientCost));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モード中に別の自分の駒を選ぶとその駒の移動モードに切り替わる()
        {
            var other = new Piece(PieceKind.Pawn, PlayerSide.Player1, config);
            board.Place(other, new BoardPosition(0, 5));
            controller.SelectSquare(new BoardPosition(3, 0));

            var result = controller.SelectSquare(new BoardPosition(0, 5));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.EnteredMoveMode));
            Assert.That(controller.SelectedPiece, Is.SameAs(other));
        }

        [Test]
        public void 移動モードでないとき敵の駒を選んでも何も起きない()
        {
            var result = controller.SelectSquare(new BoardPosition(4, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Ignored));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 移動モードでないとき空のマスを選んでも何も起きない()
        {
            var result = controller.SelectSquare(new BoardPosition(6, 6));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Ignored));
        }

        [Test]
        public void 盤の外の座標を渡しても何も起きない()
        {
            var result = controller.SelectSquare(new BoardPosition(-1, 20));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Ignored));
        }

        [Test]
        public void コストが足りないときは移動モードに入らず理由が返る()
        {
            cost.TryPay(2);

            var result = controller.SelectSquare(new BoardPosition(3, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.InsufficientCost));
            Assert.That(controller.IsMoveMode, Is.False);
            Assert.That(controller.MovablePositions, Is.Empty);
        }

        [Test]
        public void コストが足りないときでも敵の駒を選んだだけなら理由は出さない()
        {
            cost.TryPay(2);

            var result = controller.SelectSquare(new BoardPosition(4, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.Ignored));
        }

        [Test]
        public void 移動してコストが尽きたら次の駒は選べない()
        {
            controller.SelectSquare(new BoardPosition(3, 0));
            controller.SelectSquare(new BoardPosition(3, 1));
            controller.SelectSquare(new BoardPosition(3, 1));
            controller.SelectSquare(new BoardPosition(3, 2));
            Assert.That(cost.Remaining, Is.EqualTo(0));

            var result = controller.SelectSquare(new BoardPosition(3, 2));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.InsufficientCost));
        }

        [Test]
        public void 動ける先がない駒は移動モードに入らない()
        {
            // 左は盤の外、右は敵、上と下も駒で塞ぐ
            var corner = new Piece(PieceKind.Pawn, PlayerSide.Player1, config);
            board.Place(corner, new BoardPosition(0, 7));
            board.Place(new Piece(PieceKind.Pawn, PlayerSide.Player2, config), new BoardPosition(1, 7));
            board.Place(new Piece(PieceKind.Pawn, PlayerSide.Player2, config), new BoardPosition(0, 6));

            var result = controller.SelectSquare(new BoardPosition(0, 7));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.NoDestination));
            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void 操作するプレイヤーを変えると相手の駒を選べる()
        {
            controller.ActivePlayer = PlayerSide.Player2;

            var result = controller.SelectSquare(new BoardPosition(4, 0));

            Assert.That(result, Is.EqualTo(SquareSelectionResult.EnteredMoveMode));
            Assert.That(controller.SelectedPiece, Is.SameAs(enemy));
        }

        [Test]
        public void 操作するプレイヤーを変えると移動モードを抜ける()
        {
            controller.SelectSquare(new BoardPosition(3, 0));

            controller.ActivePlayer = PlayerSide.Player2;

            Assert.That(controller.IsMoveMode, Is.False);
        }

        [Test]
        public void コンストラクターはnullを拒否する()
        {
            Assert.Throws<System.ArgumentNullException>(() => new MoveController(null, cost, PlayerSide.Player1));
            Assert.Throws<System.ArgumentNullException>(() => new MoveController(board, null, PlayerSide.Player1));
        }
    }
}
