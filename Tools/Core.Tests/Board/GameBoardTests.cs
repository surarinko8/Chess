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
        public void TryMoveTo_盤の中の空いたマスへ動かせる()
        {
            // 盤は駒の種類ごとの規則を見ない (規則は IMoveRule、docs/decisions/0021)。離れたマスへも動かせる
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(0, 0));

            Assert.That(board.TryMoveTo(piece, new BoardPosition(4, 3)), Is.True);
            board.TryGetPosition(piece, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(4, 3)));
            Assert.That(board.TryGetPieceAt(new BoardPosition(0, 0), out _), Is.False);
            Assert.That(board.TryGetPieceAt(new BoardPosition(4, 3), out var found), Is.True);
            Assert.That(found, Is.SameAs(piece));
        }

        [TestCase(-1, 0)]
        [TestCase(5, 0)]
        [TestCase(0, 4)]
        public void TryMoveTo_盤の外へは失敗し位置は変わらない(int x, int y)
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(0, 0));

            Assert.That(board.TryMoveTo(piece, new BoardPosition(x, y)), Is.False);
            board.TryGetPosition(piece, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(0, 0)));
        }

        [Test]
        public void TryMoveTo_駒のいるマスへは失敗し位置は変わらない()
        {
            var board = CreateBoard();
            var mine = CreatePiece();
            var enemy = CreatePiece(PlayerSide.Player2);
            board.Place(mine, new BoardPosition(0, 0));
            board.Place(enemy, new BoardPosition(3, 2));

            Assert.That(board.TryMoveTo(mine, new BoardPosition(3, 2)), Is.False);
            Assert.That(board.TryMoveTo(mine, new BoardPosition(0, 0)), Is.False);
            board.TryGetPosition(mine, out var pos);
            Assert.That(pos, Is.EqualTo(new BoardPosition(0, 0)));
            board.TryGetPieceAt(new BoardPosition(3, 2), out var occupant);
            Assert.That(occupant, Is.SameAs(enemy));
        }

        [Test]
        public void TryMoveTo_置いていない駒とnullは例外()
        {
            Assert.Throws<ArgumentException>(() => CreateBoard().TryMoveTo(CreatePiece(), new BoardPosition(0, 0)));
            Assert.Throws<ArgumentNullException>(() => CreateBoard().TryMoveTo(null, new BoardPosition(0, 0)));
        }

        [Test]
        public void HasMoved_置いただけの駒は動いていない()
        {
            var board = CreateBoard();
            var placed = CreatePiece();
            var initial = CreatePiece(PlayerSide.Player2);
            board.Place(placed, new BoardPosition(2, 2));
            Assert.That(board.TryPlaceInitial(initial, 1), Is.True);

            Assert.That(board.HasMoved(placed), Is.False);
            Assert.That(board.HasMoved(initial), Is.False);
        }

        [Test]
        public void HasMoved_行き先指定でも向き指定でも動けば記録する()
        {
            var board = CreateBoard();
            var a = CreatePiece();
            var b = CreatePiece(PlayerSide.Player2);
            board.Place(a, new BoardPosition(0, 0));
            board.Place(b, new BoardPosition(4, 3));

            board.TryMoveTo(a, new BoardPosition(2, 2));
            board.TryMove(b, Direction.Down);

            Assert.That(board.HasMoved(a), Is.True);
            Assert.That(board.HasMoved(b), Is.True);
        }

        [Test]
        public void HasMoved_動けなかったときは記録しない()
        {
            var board = CreateBoard();
            var piece = CreatePiece();
            board.Place(piece, new BoardPosition(0, 0));

            board.TryMove(piece, Direction.Down);
            board.TryMoveTo(piece, new BoardPosition(9, 9));

            Assert.That(board.HasMoved(piece), Is.False);
        }

        [Test]
        public void HasMoved_盤上にない駒は動いていない_nullは例外()
        {
            Assert.That(CreateBoard().HasMoved(CreatePiece()), Is.False);
            Assert.Throws<ArgumentNullException>(() => CreateBoard().HasMoved(null));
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
    

        [Test]
        public void Swap_2つの駒の位置を入れ替える()
        {
            // 入れ替えの仮面が使う 駒のいるマスへは TryMoveTo で動かせないので、入れ替えは別の操作にする (docs/decisions/0028)
            var board = CreateBoard();
            var a = CreatePiece(PlayerSide.Player1);
            var b = CreatePiece(PlayerSide.Player2);
            board.Place(a, new BoardPosition(0, 0));
            board.Place(b, new BoardPosition(3, 2));

            board.Swap(a, b);

            Assert.That(board.TryGetPosition(a, out var posA) && posA == new BoardPosition(3, 2), Is.True);
            Assert.That(board.TryGetPosition(b, out var posB) && posB == new BoardPosition(0, 0), Is.True);
            Assert.That(board.TryGetPieceAt(new BoardPosition(3, 2), out var atA) && atA == a, Is.True);
            Assert.That(board.TryGetPieceAt(new BoardPosition(0, 0), out var atB) && atB == b, Is.True);
        }

        [Test]
        public void Swap_nullや盤上にない駒や同じ駒なら例外で_位置は変わらない()
        {
            var board = CreateBoard();
            var a = CreatePiece(PlayerSide.Player1);
            var b = CreatePiece(PlayerSide.Player2);
            var outside = CreatePiece(PlayerSide.Player2);
            board.Place(a, new BoardPosition(0, 0));
            board.Place(b, new BoardPosition(3, 2));

            Assert.Throws<ArgumentNullException>(() => board.Swap(null, b));
            Assert.Throws<ArgumentNullException>(() => board.Swap(a, null));
            Assert.Throws<ArgumentException>(() => board.Swap(a, outside));
            Assert.Throws<ArgumentException>(() => board.Swap(a, a));

            Assert.That(board.TryGetPosition(a, out var posA) && posA == new BoardPosition(0, 0), Is.True);
            Assert.That(board.TryGetPosition(b, out var posB) && posB == new BoardPosition(3, 2), Is.True);
        }
    }
}
