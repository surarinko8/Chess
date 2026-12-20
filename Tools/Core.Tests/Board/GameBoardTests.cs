using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Config;
using Chess.Core.Pieces;
using NUnit.Framework;

namespace Chess.Core.Tests.Board
{
    public class GameBoardTests
    {
        private static readonly GameConfig Config = new GameConfig(5, 4, 10, 30, false);

        private static GameBoard CreateBoard() => new GameBoard(Config);

        private static Piece CreatePiece(PlayerSide owner = PlayerSide.Player1, PieceKind kind = PieceKind.Pawn)
            => new Piece(kind, owner, Config);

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
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(2, 2));

            Assert.That(board.TryGetPosition(piece, out var pos), Is.True);
            Assert.That(pos, Is.EqualTo(new BoardPosition(2, 2)));
        }

        [Test]
        public void Place_置いたマスからその駒を取得できる()
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(2, 2));

            Assert.That(board.TryGetPieceAt(new BoardPosition(2, 2), out var found), Is.True);
            Assert.That(found, Is.SameAs(piece));
        }

        [Test]
        public void TryGetPieceAt_駒のいないマスはfalse()
        {
            var board = CreateBoard();
            board.Place(CreatePiece(), new BoardPosition(2, 2));

            Assert.That(board.TryGetPieceAt(new BoardPosition(1, 1), out var found), Is.False);
            Assert.That(found, Is.Null);
        }

        [Test]
        public void TryGetPosition_置いていない駒はfalse()
        {
            Assert.That(CreateBoard().TryGetPosition(CreatePiece(), out _), Is.False);
        }

        [Test]
        public void TryGetPosition_駒がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => CreateBoard().TryGetPosition(null, out _));
        }

        [Test]
        public void Place_同じ種類と持ち主でも別の駒として扱う()
        {
            // 駒は参照で区別する (docs/decisions/0007)。中身が同じでも別の駒。
            var board = CreateBoard();
            var a = CreatePiece(PlayerSide.Player1, PieceKind.Bishop);
            var b = CreatePiece(PlayerSide.Player1, PieceKind.Bishop);
            board.Place(a, new BoardPosition(0, 0));
            board.Place(b, new BoardPosition(3, 3));

            board.TryGetPosition(a, out var posA);
            board.TryGetPosition(b, out var posB);
            Assert.That(posA, Is.EqualTo(new BoardPosition(0, 0)));
            Assert.That(posB, Is.EqualTo(new BoardPosition(3, 3)));
        }

        [Test]
        public void Place_盤の外には置けない()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateBoard().Place(CreatePiece(), new BoardPosition(5, 0)));
        }

        [Test]
        public void Place_同じ駒を2回置くと例外()
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(0, 0));

            Assert.Throws<ArgumentException>(() => board.Place(piece, new BoardPosition(1, 1)));
        }

        [Test]
        public void Place_駒のいるマスには置けない()
        {
            // #11 の決定までは仮に、別の駒がいるマスには置けないとする。
            var board = CreateBoard();
            board.Place(CreatePiece(PlayerSide.Player1), new BoardPosition(0, 0));

            Assert.Throws<ArgumentException>(() => board.Place(CreatePiece(PlayerSide.Player2), new BoardPosition(0, 0)));
        }

        [Test]
        public void Place_駒がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => CreateBoard().Place(null, new BoardPosition(0, 0)));
        }

        [TestCase(Direction.Up, 2, 3)]
        [TestCase(Direction.Down, 2, 1)]
        [TestCase(Direction.Left, 1, 2)]
        [TestCase(Direction.Right, 3, 2)]
        public void TryMove_上下左右に1マス移動できる(Direction direction, int expectedX, int expectedY)
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(2, 2));

            Assert.That(board.TryMove(piece, direction), Is.True);
            board.TryGetPosition(piece, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(expectedX, expectedY)));
        }

        [Test]
        public void TryMove_移動するとマスの駒も移る()
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(2, 2));

            board.TryMove(piece, Direction.Up);

            Assert.That(board.TryGetPieceAt(new BoardPosition(2, 2), out _), Is.False);
            Assert.That(board.TryGetPieceAt(new BoardPosition(2, 3), out var found), Is.True);
            Assert.That(found, Is.SameAs(piece));
        }

        [TestCase(0, 0, Direction.Left)]
        [TestCase(0, 0, Direction.Down)]
        [TestCase(4, 3, Direction.Right)]
        [TestCase(4, 3, Direction.Up)]
        public void TryMove_盤の外へは失敗し位置は変わらない(int x, int y, Direction direction)
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            var start = new BoardPosition(x, y);
            board.Place(piece, start);

            Assert.That(board.TryMove(piece, direction), Is.False);
            board.TryGetPosition(piece, out var pos);
            Assert.That(pos, Is.EqualTo(start));
            Assert.That(board.TryGetPieceAt(start, out var found), Is.True);
            Assert.That(found, Is.SameAs(piece));
        }

        [Test]
        public void TryMove_敵の駒のいるマスへは失敗し位置は変わらない()
        {
            // #11 の決定までは仮に「入れない」とする。
            var board = CreateBoard();
            var mine = CreatePiece(PlayerSide.Player1);
            var enemy = CreatePiece(PlayerSide.Player2);
            board.Place(mine, new BoardPosition(0, 0));
            board.Place(enemy, new BoardPosition(1, 0));

            Assert.That(board.TryMove(mine, Direction.Right), Is.False);
            board.TryGetPosition(mine, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(0, 0)));
            board.TryGetPieceAt(new BoardPosition(1, 0), out var occupant);
            Assert.That(occupant, Is.SameAs(enemy));
        }

        [Test]
        public void TryMove_置いていない駒は例外()
        {
            Assert.Throws<ArgumentException>(() => CreateBoard().TryMove(CreatePiece(), Direction.Up));
        }

        [Test]
        public void TryMove_駒がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => CreateBoard().TryMove(null, Direction.Up));
        }

        [Test]
        public void CanMove_動かせるかだけを返し盤は変えない()
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(0, 0));

            Assert.That(board.CanMove(piece, Direction.Up), Is.True);
            Assert.That(board.CanMove(piece, Direction.Down), Is.False);
            board.TryGetPosition(piece, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(0, 0)));
        }

        [Test]
        public void CanMove_駒のいるマスへは動かせない()
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(0, 0));
            board.Place(CreatePiece(PlayerSide.Player2), new BoardPosition(1, 0));

            Assert.That(board.CanMove(piece, Direction.Right), Is.False);
        }

        [Test]
        public void CanMove_盤上にない駒は例外()
        {
            Assert.Throws<ArgumentException>(() => CreateBoard().CanMove(CreatePiece(), Direction.Up));
        }

        [Test]
        public void GetMovablePositions_中央の駒は上下左右の4マスをDirectionの順で返す()
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(2, 2));

            var result = Movable(board, piece);

            Assert.That(result, Is.EqualTo(new[]
            {
                new BoardPosition(2, 3), new BoardPosition(2, 1), new BoardPosition(1, 2), new BoardPosition(3, 2),
            }));
        }

        [Test]
        public void GetMovablePositions_角では盤の外を含まない()
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(0, 0));

            Assert.That(Movable(board, piece),
                Is.EqualTo(new[] { new BoardPosition(0, 1), new BoardPosition(1, 0) }));
        }

        [Test]
        public void GetMovablePositions_端では盤の外を含まない()
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(4, 2));

            Assert.That(Movable(board, piece),
                Is.EqualTo(new[] { new BoardPosition(4, 3), new BoardPosition(4, 1), new BoardPosition(3, 2) }));
        }

        [Test]
        public void GetMovablePositions_駒のいるマスは含まない()
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(2, 2));
            board.Place(CreatePiece(PlayerSide.Player2), new BoardPosition(2, 3));
            board.Place(CreatePiece(PlayerSide.Player1), new BoardPosition(1, 2));

            Assert.That(Movable(board, piece),
                Is.EqualTo(new[] { new BoardPosition(2, 1), new BoardPosition(3, 2) }));
        }

        /// <summary>バッファを新しく作って盤の移動先を取る。</summary>
        private static List<BoardPosition> Movable(GameBoard board, Piece piece)
        {
            var results = new List<BoardPosition>();
            board.GetMovablePositions(piece, results);
            return results;
        }

        [Test]
        public void GetMovablePositions_バッファの前の中身を消してから書く()
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(0, 0));
            var results = new List<BoardPosition> { new BoardPosition(4, 4), new BoardPosition(3, 3), new BoardPosition(2, 2) };

            board.GetMovablePositions(piece, results);

            Assert.That(results, Is.EqualTo(new[] { new BoardPosition(0, 1), new BoardPosition(1, 0) }));
        }

        [Test]
        public void GetMovablePositions_バッファがnullなら例外()
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(2, 2));

            Assert.Throws<ArgumentNullException>(() => board.GetMovablePositions(piece, null));
        }

        [Test]
        public void GetMovablePositions_盤上にない駒は例外()
        {
            Assert.Throws<ArgumentException>(() => CreateBoard().GetMovablePositions(CreatePiece(), new List<BoardPosition>()));
        }

        [Test]
        public void GetMovablePositions_nullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => CreateBoard().GetMovablePositions(null, new List<BoardPosition>()));
        }

        [Test]
        public void Pieces_置いた駒と動かした後の位置を返す()
        {
            var board = CreateBoard();
            var a = CreatePiece();
            var b = CreatePiece(PlayerSide.Player2);
            board.Place(a, new BoardPosition(1, 1));
            board.Place(b, new BoardPosition(3, 2));
            board.TryMove(a, Direction.Up);

            var pieces = board.Pieces;

            Assert.That(pieces.Count, Is.EqualTo(2));
            Assert.That(pieces[a], Is.EqualTo(new BoardPosition(1, 2)));
            Assert.That(pieces[b], Is.EqualTo(new BoardPosition(3, 2)));
        }

        [Test]
        public void Pieces_空の盤では空()
        {
            Assert.That(CreateBoard().Pieces.Count, Is.EqualTo(0));
        }

        [Test]
        public void Pieces_同じ一覧が盤の変化に追従し_書き換え用の型へは変換できない()
        {
            var board = CreateBoard();
            var view = board.Pieces;
            board.Place(CreatePiece(), new BoardPosition(0, 0));

            Assert.That(view.Count, Is.EqualTo(1));
            Assert.That(board.Pieces, Is.SameAs(view));
            Assert.That(view is System.Collections.Generic.IDictionary<Piece, BoardPosition>, Is.False);
        }
    }
}
