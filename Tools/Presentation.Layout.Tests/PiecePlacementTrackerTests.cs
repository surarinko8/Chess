using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Config;
using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>盤の駒の差分 (<see cref="PiecePlacementTracker"/>) のテスト (Issue #25、docs/decisions/0013)。</summary>
    public class PiecePlacementTrackerTests
    {
        /// <summary>受け取った通知を順に記録する。</summary>
        private sealed class RecordingListener : IPiecePlacementListener
        {
            /// <summary>受け取った通知 ("種類 駒 マス" の形)。</summary>
            public readonly List<string> Events = new List<string>();

            /// <summary>現れた通知を記録する。</summary>
            public void OnPieceAppeared(Piece piece, BoardPosition position) => Events.Add($"Appeared {piece} {position}");

            /// <summary>動いた通知を記録する。</summary>
            public void OnPieceMoved(Piece piece, BoardPosition position) => Events.Add($"Moved {piece} {position}");

            /// <summary>消えた通知を記録する。</summary>
            public void OnPieceRemoved(Piece piece) => Events.Add($"Removed {piece}");
        }

        private GameConfig config;
        private GameBoard board;
        private Piece knight;
        private Piece queen;
        private PiecePlacementTracker tracker;
        private RecordingListener listener;

        [SetUp]
        public void SetUp()
        {
            config = GameConfig.Standard;
            board = new GameBoard(config);
            knight = new Piece(PieceKind.Knight, PlayerSide.Player1, config);
            queen = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            board.Place(knight, new BoardPosition(3, 0));
            board.Place(queen, new BoardPosition(4, 7));
            tracker = new PiecePlacementTracker();
            listener = new RecordingListener();
        }

        [Test]
        public void 最初の同期では盤のすべての駒が行の小さい順に現れる()
        {
            tracker.Sync(board, listener);

            Assert.That(listener.Events, Is.EqualTo(new[]
            {
                $"Appeared {knight} {new BoardPosition(3, 0)}",
                $"Appeared {queen} {new BoardPosition(4, 7)}",
            }));
        }

        [Test]
        public void 盤の端の駒も見つかり同じ行では列の小さい順に現れる()
        {
            // 角 (7,7) と左端 (0,7) に置き、最後の行・最後の列まで調べることと、同じ行の並び順を確かめる
            var corner = new Piece(PieceKind.Rook, PlayerSide.Player2, config);
            var left = new Piece(PieceKind.Pawn, PlayerSide.Player2, config);
            board.Place(corner, new BoardPosition(7, 7));
            board.Place(left, new BoardPosition(0, 7));

            tracker.Sync(board, listener);

            Assert.That(listener.Events, Is.EqualTo(new[]
            {
                $"Appeared {knight} {new BoardPosition(3, 0)}",
                $"Appeared {left} {new BoardPosition(0, 7)}",
                $"Appeared {queen} {new BoardPosition(4, 7)}",
                $"Appeared {corner} {new BoardPosition(7, 7)}",
            }));
        }

        [Test]
        public void 盤が変わっていなければ何も通知しない()
        {
            tracker.Sync(board, listener);
            listener.Events.Clear();

            tracker.Sync(board, listener);

            Assert.That(listener.Events, Is.Empty);
        }

        [Test]
        public void 動いた駒だけ新しいマスを通知する()
        {
            tracker.Sync(board, listener);
            listener.Events.Clear();
            board.TryMove(knight, Direction.Up);

            tracker.Sync(board, listener);

            Assert.That(listener.Events, Is.EqualTo(new[] { $"Moved {knight} {new BoardPosition(3, 1)}" }));
        }

        [Test]
        public void 駒が動いたり増えたりした後でも行の小さい順_同じ行では列の小さい順に通知する()
        {
            tracker.Sync(board, listener);
            listener.Events.Clear();
            // 盤の内部の並び (騎士, クイーン, ルーク) と通知の並びが違うようにする
            var rook = new Piece(PieceKind.Rook, PlayerSide.Player1, config);
            board.Place(rook, new BoardPosition(0, 0));
            board.TryMove(knight, Direction.Left);
            board.TryMove(queen, Direction.Down);

            tracker.Sync(board, listener);

            Assert.That(listener.Events, Is.EqualTo(new[]
            {
                $"Appeared {rook} {new BoardPosition(0, 0)}",
                $"Moved {knight} {new BoardPosition(2, 0)}",
                $"Moved {queen} {new BoardPosition(4, 6)}",
            }));
        }

        [Test]
        public void 後から盤に置かれた駒は現れたと通知する()
        {
            tracker.Sync(board, listener);
            listener.Events.Clear();
            var pawn = new Piece(PieceKind.Pawn, PlayerSide.Player1, config);
            board.Place(pawn, new BoardPosition(0, 0));

            tracker.Sync(board, listener);

            Assert.That(listener.Events, Is.EqualTo(new[] { $"Appeared {pawn} {new BoardPosition(0, 0)}" }));
        }

        [Test]
        public void 盤にいなくなった駒は消えたと通知する()
        {
            tracker.Sync(board, listener);
            listener.Events.Clear();
            // GameBoard には駒を取り除く操作がまだないので、クイーンのいない盤と同期して「盤から消えた」状態を作る
            var next = new GameBoard(config);
            next.Place(knight, new BoardPosition(3, 0));

            tracker.Sync(next, listener);

            Assert.That(listener.Events, Is.EqualTo(new[] { $"Removed {queen}" }));
        }

        [Test]
        public void 消えた駒が盤に戻ると再び現れたと通知する()
        {
            tracker.Sync(board, listener);
            var without = new GameBoard(config);
            without.Place(knight, new BoardPosition(3, 0));
            tracker.Sync(without, listener);
            listener.Events.Clear();

            tracker.Sync(board, listener);

            Assert.That(listener.Events, Is.EqualTo(new[] { $"Appeared {queen} {new BoardPosition(4, 7)}" }));
        }

        [Test]
        public void 消えた駒は次の同期では再び通知しない()
        {
            tracker.Sync(board, listener);
            var without = new GameBoard(config);
            without.Place(knight, new BoardPosition(3, 0));
            tracker.Sync(without, listener);
            listener.Events.Clear();

            tracker.Sync(without, listener);

            Assert.That(listener.Events, Is.Empty);
        }

        [Test]
        public void Resetすると次の同期ですべての駒が改めて現れる()
        {
            tracker.Sync(board, listener);
            listener.Events.Clear();

            tracker.Reset();
            tracker.Sync(board, listener);

            Assert.That(listener.Events, Is.EqualTo(new[]
            {
                $"Appeared {knight} {new BoardPosition(3, 0)}",
                $"Appeared {queen} {new BoardPosition(4, 7)}",
            }));
        }

        [Test]
        public void 盤かリスナーがnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => tracker.Sync(null, listener));
            Assert.Throws<ArgumentNullException>(() => tracker.Sync(board, null));
        }
    }
}
