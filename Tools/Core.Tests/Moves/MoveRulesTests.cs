using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Config;
using Chess.Core.Moves;
using Chess.Core.Pieces;
using NUnit.Framework;

namespace Chess.Core.Tests.Moves
{
    /// <summary>
    /// 駒の種類ごとの移動の規則 (<see cref="IMoveRule"/>) のテスト (docs/design/game-design.md「動ける範囲と移動のコスト」「特殊能力」、#89、docs/decisions/0021)。
    /// </summary>
    public class MoveRulesTests
    {
        private static readonly GameConfig Config = GameConfig.Standard;

        private static Piece Make(PieceKind kind, PlayerSide owner = PlayerSide.Player1) => new Piece(kind, owner, Config);

        /// <summary>駒を1つだけ置いた 8×8 の盤を作る。</summary>
        private static (GameBoard board, Piece piece) Single(PieceKind kind, int x, int y, PlayerSide owner = PlayerSide.Player1)
        {
            var board = new GameBoard(Config);
            var piece = Make(kind, owner);
            board.Place(piece, new BoardPosition(x, y));
            return (board, piece);
        }

        /// <summary>駒の種類の規則で、行き先とコストの一覧を新しいバッファに取る。</summary>
        private static List<MoveOption> Options(GameBoard board, Piece piece)
        {
            var results = new List<MoveOption>();
            MoveRules.For(piece.Kind).GetMoveOptions(board, piece, results);
            return results;
        }

        private static MoveOption O(int x, int y, int cost) => new MoveOption(new BoardPosition(x, y), cost);

        /// <summary>盤の外を少し含めた、すべての座標。</summary>
        private static IEnumerable<BoardPosition> AllSquaresWithMargin()
        {
            for (int x = -2; x < Config.BoardWidth + 2; x++)
            {
                for (int y = -2; y < Config.BoardHeight + 2; y++)
                {
                    yield return new BoardPosition(x, y);
                }
            }
        }

        /// <summary>
        /// 一覧 (GetMoveOptions) と1マスの問い合わせ (TryGetMoveCost) が食い違わないことを、盤の外も含めた全マスで確かめる。
        /// Match は問い合わせで移動し、画面は一覧で光らせるので、ずれると光ったマスへ動けなくなる。
        /// </summary>
        private static void AssertQueryMatchesOptions(GameBoard board, Piece piece)
        {
            var rule = MoveRules.For(piece.Kind);
            var options = Options(board, piece);
            foreach (var square in AllSquaresWithMargin())
            {
                var expected = options.Where(o => o.Destination == square).ToList();
                var found = rule.TryGetMoveCost(board, piece, square, out var cost);
                Assert.That(found, Is.EqualTo(expected.Count == 1), $"{piece.Kind} → {square}");
                if (found)
                {
                    Assert.That(cost, Is.EqualTo(expected[0].Cost), $"{piece.Kind} → {square} のコスト");
                }
            }
        }

        // ---- 規則の引き当て ----

        [TestCase(PieceKind.Pawn, typeof(PawnMoveRule))]
        [TestCase(PieceKind.Knight, typeof(KnightMoveRule))]
        [TestCase(PieceKind.Bishop, typeof(BishopMoveRule))]
        [TestCase(PieceKind.Rook, typeof(RookMoveRule))]
        [TestCase(PieceKind.Queen, typeof(QueenMoveRule))]
        [TestCase(PieceKind.King, typeof(KingMoveRule))]
        public void For_駒の種類ごとの規則を返す(PieceKind kind, Type expected)
        {
            Assert.That(MoveRules.For(kind), Is.TypeOf(expected));
        }

        [Test]
        public void For_同じ種類には同じインスタンスを返す()
        {
            Assert.That(MoveRules.For(PieceKind.Rook), Is.SameAs(MoveRules.For(PieceKind.Rook)));
        }

        [Test]
        public void For_定義されていない種類は例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MoveRules.For((PieceKind)99));
        }

        // ---- ポーン ----

        [Test]
        public void ポーン_一番手前の行では前に2マスまでと左右と後ろに1マス_前に2マスもコスト1()
        {
            var (board, pawn) = Single(PieceKind.Pawn, 3, 0);

            Assert.That(Options(board, pawn), Is.EquivalentTo(new[]
            {
                O(3, 1, 1), O(3, 2, 1), O(2, 0, 1), O(4, 0, 1),
            }));
        }

        [Test]
        public void ポーン_2Pは盤の上の端が一番手前で前は下向き()
        {
            var (board, pawn) = Single(PieceKind.Pawn, 3, Config.BoardHeight - 1, PlayerSide.Player2);
            int top = Config.BoardHeight - 1;

            Assert.That(Options(board, pawn), Is.EquivalentTo(new[]
            {
                O(3, top - 1, 1), O(3, top - 2, 1), O(2, top, 1), O(4, top, 1),
            }));
        }

        [Test]
        public void ポーン_自分から見て一番手前でない行では前に1マスだけ()
        {
            var (board1, pawn1) = Single(PieceKind.Pawn, 3, 3);
            var (board2, pawn2) = Single(PieceKind.Pawn, 3, 3, PlayerSide.Player2);
            // 1P から見て手前の行 (下端) は 2P から見ると一番奥なので、2P は 1 マスだけ
            var (board3, pawn3) = Single(PieceKind.Pawn, 3, 0, PlayerSide.Player2);

            Assert.That(Options(board1, pawn1), Is.EquivalentTo(new[] { O(3, 4, 1), O(2, 3, 1), O(4, 3, 1), O(3, 2, 1) }));
            Assert.That(Options(board2, pawn2), Is.EquivalentTo(new[] { O(3, 2, 1), O(2, 3, 1), O(4, 3, 1), O(3, 4, 1) }));
            Assert.That(Options(board3, pawn3), Is.EquivalentTo(new[] { O(2, 0, 1), O(4, 0, 1), O(3, 1, 1) }));
        }

        [Test]
        public void ポーン_前に2マス進むコストは1で_進んだ先では前に1マスだけ()
        {
            var (board, pawn) = Single(PieceKind.Pawn, 3, 0);
            var rule = MoveRules.For(PieceKind.Pawn);

            Assert.That(rule.TryGetMoveCost(board, pawn, new BoardPosition(3, 2), out var cost), Is.True);
            Assert.That(cost, Is.EqualTo(1));
            Assert.That(board.TryMoveTo(pawn, new BoardPosition(3, 2)), Is.True);
            Assert.That(rule.TryGetMoveCost(board, pawn, new BoardPosition(3, 3), out cost), Is.True);
            Assert.That(cost, Is.EqualTo(1));
            Assert.That(rule.TryGetMoveCost(board, pawn, new BoardPosition(3, 4), out _), Is.False);
        }

        [Test]
        public void ポーン_一番手前の行に戻ればもう一度前に2マス進める()
        {
            var (board, pawn) = Single(PieceKind.Pawn, 3, 0);
            board.TryMoveTo(pawn, new BoardPosition(3, 1));
            Assert.That(Options(board, pawn).Select(o => o.Destination), Does.Not.Contain(new BoardPosition(3, 3)));

            board.TryMoveTo(pawn, new BoardPosition(3, 0));

            Assert.That(MoveRules.For(PieceKind.Pawn).TryGetMoveCost(board, pawn, new BoardPosition(3, 2), out var cost), Is.True);
            Assert.That(cost, Is.EqualTo(1));
        }

        [Test]
        public void ポーン_一番手前の行は盤の広さで変わる()
        {
            var config = new GameConfig(6, 6, 10, 30, false);
            var board = new GameBoard(config);
            var p1 = new Piece(PieceKind.Pawn, PlayerSide.Player1, config);
            var p2 = new Piece(PieceKind.Pawn, PlayerSide.Player2, config);
            board.Place(p1, new BoardPosition(1, 0));
            board.Place(p2, new BoardPosition(4, 5));

            Assert.That(Options(board, p1), Does.Contain(O(1, 2, 1)));
            Assert.That(Options(board, p2), Does.Contain(O(4, 3, 1)));
            // 8×8 の盤なら一番手前でない行 (6×6 の上端の1つ手前) では 1 マスだけ
            board.TryMoveTo(p2, new BoardPosition(4, 4));
            Assert.That(Options(board, p2).Select(o => o.Destination), Does.Not.Contain(new BoardPosition(4, 2)));
        }

        [Test]
        public void ポーン_初期配置のすぐあとは前に2マス進める()
        {
            var board = new GameBoard(Config);
            var pawn = Make(PieceKind.Pawn);
            Assert.That(board.TryPlaceInitial(pawn, 3), Is.True);

            Assert.That(Options(board, pawn), Does.Contain(O(3, 2, 1)));
        }

        [Test]
        public void ポーン_前の1マス目に駒がいると前へは進めない()
        {
            var (board, pawn) = Single(PieceKind.Pawn, 3, 0);
            board.Place(Make(PieceKind.King, PlayerSide.Player2), new BoardPosition(3, 1));

            Assert.That(Options(board, pawn), Is.EquivalentTo(new[] { O(2, 0, 1), O(4, 0, 1) }));
        }

        [Test]
        public void ポーン_前の2マス目に駒がいると1マスだけ進める()
        {
            var (board, pawn) = Single(PieceKind.Pawn, 3, 0);
            board.Place(Make(PieceKind.King, PlayerSide.Player2), new BoardPosition(3, 2));

            Assert.That(Options(board, pawn), Does.Contain(O(3, 1, 1)));
            Assert.That(Options(board, pawn).Select(o => o.Destination), Does.Not.Contain(new BoardPosition(3, 2)));
        }

        [Test]
        public void ポーン_斜めには動けない()
        {
            var (board, pawn) = Single(PieceKind.Pawn, 3, 3);

            Assert.That(MoveRules.For(PieceKind.Pawn).TryGetMoveCost(board, pawn, new BoardPosition(4, 4), out _), Is.False);
        }

        [Test]
        public void ポーン_盤の端では盤の外を含まない()
        {
            var (board, pawn) = Single(PieceKind.Pawn, 0, 7);

            Assert.That(Options(board, pawn), Is.EquivalentTo(new[] { O(1, 7, 1), O(0, 6, 1) }));
        }

        // ---- ナイト ----

        [Test]
        public void ナイト_L字の8マス_1回につき2()
        {
            var (board, knight) = Single(PieceKind.Knight, 3, 3);

            Assert.That(Options(board, knight), Is.EquivalentTo(new[]
            {
                O(4, 5, 2), O(2, 5, 2), O(5, 4, 2), O(1, 4, 2),
                O(5, 2, 2), O(1, 2, 2), O(4, 1, 2), O(2, 1, 2),
            }));
        }

        [Test]
        public void ナイト_間の駒は飛び越える()
        {
            var (board, knight) = Single(PieceKind.Knight, 3, 3);
            // 周りの8マスをすべて塞いでも、L 字の先へ跳べる
            foreach (var (x, y) in new[] { (2, 2), (3, 2), (4, 2), (2, 3), (4, 3), (2, 4), (3, 4), (4, 4) })
            {
                board.Place(Make(PieceKind.Pawn, PlayerSide.Player2), new BoardPosition(x, y));
            }

            Assert.That(Options(board, knight), Has.Count.EqualTo(8));
        }

        [Test]
        public void ナイト_駒のいるマスと盤の外は行き先に含めない()
        {
            var (board, knight) = Single(PieceKind.Knight, 0, 0);
            board.Place(Make(PieceKind.King, PlayerSide.Player2), new BoardPosition(1, 2));

            Assert.That(Options(board, knight), Is.EqualTo(new[] { O(2, 1, 2) }));
        }

        // ---- ビショップ・ルーク・クイーン ----

        [Test]
        public void ビショップ_斜め4方向に盤の端まで_1マスにつき1()
        {
            var (board, bishop) = Single(PieceKind.Bishop, 2, 1);

            Assert.That(Options(board, bishop), Is.EquivalentTo(new[]
            {
                // 左上
                O(1, 2, 1), O(0, 3, 2),
                // 右上
                O(3, 2, 1), O(4, 3, 2), O(5, 4, 3), O(6, 5, 4), O(7, 6, 5),
                // 左下
                O(1, 0, 1),
                // 右下
                O(3, 0, 1),
            }));
        }

        [Test]
        public void ルーク_上下左右に盤の端まで_1マスにつき1()
        {
            var (board, rook) = Single(PieceKind.Rook, 0, 0);

            var expected = Enumerable.Range(1, 7).Select(d => O(0, d, d))
                .Concat(Enumerable.Range(1, 7).Select(d => O(d, 0, d)));
            Assert.That(Options(board, rook), Is.EquivalentTo(expected));
        }

        [Test]
        public void ルーク_途中に駒がいるとその手前まで()
        {
            var (board, rook) = Single(PieceKind.Rook, 0, 0);
            board.Place(Make(PieceKind.King, PlayerSide.Player2), new BoardPosition(0, 3));
            board.Place(Make(PieceKind.Pawn, PlayerSide.Player1), new BoardPosition(2, 0));

            Assert.That(Options(board, rook), Is.EquivalentTo(new[] { O(0, 1, 1), O(0, 2, 2), O(1, 0, 1) }));
        }

        [Test]
        public void クイーン_8方向に盤の端まで_1マスにつき1()
        {
            var (board, queen) = Single(PieceKind.Queen, 3, 3);

            var options = Options(board, queen);

            // 上4・下3・左3・右4・左上3・右上4・左下3・右下3
            Assert.That(options, Has.Count.EqualTo(27));
            Assert.That(options, Does.Contain(O(7, 7, 4)));
            Assert.That(options, Does.Contain(O(0, 0, 3)));
            Assert.That(options, Does.Contain(O(3, 7, 4)));
            Assert.That(options, Does.Contain(O(0, 3, 3)));
        }

        [Test]
        public void クイーン_途中の駒は通り抜けない()
        {
            var (board, queen) = Single(PieceKind.Queen, 3, 3);
            board.Place(Make(PieceKind.King, PlayerSide.Player2), new BoardPosition(5, 5));

            var destinations = Options(board, queen).Select(o => o.Destination).ToList();

            Assert.That(destinations, Does.Contain(new BoardPosition(4, 4)));
            Assert.That(destinations, Does.Not.Contain(new BoardPosition(5, 5)));
            Assert.That(destinations, Does.Not.Contain(new BoardPosition(6, 6)));
        }

        // ---- キング ----

        [Test]
        public void キング_8方向に1マス_1()
        {
            var (board, king) = Single(PieceKind.King, 3, 3);

            Assert.That(Options(board, king), Is.EquivalentTo(new[]
            {
                O(3, 4, 1), O(3, 2, 1), O(2, 3, 1), O(4, 3, 1),
                O(2, 4, 1), O(4, 4, 1), O(2, 2, 1), O(4, 2, 1),
            }));
        }

        [Test]
        public void キング_角では盤の外と駒のいるマスを含まない()
        {
            var (board, king) = Single(PieceKind.King, 7, 7);
            board.Place(Make(PieceKind.Pawn, PlayerSide.Player2), new BoardPosition(6, 6));

            Assert.That(Options(board, king), Is.EquivalentTo(new[] { O(7, 6, 1), O(6, 7, 1) }));
        }

        // ---- 共通 ----

        [TestCase(PieceKind.Pawn)]
        [TestCase(PieceKind.Knight)]
        [TestCase(PieceKind.Bishop)]
        [TestCase(PieceKind.Rook)]
        [TestCase(PieceKind.Queen)]
        [TestCase(PieceKind.King)]
        public void 一覧と1マスの問い合わせは食い違わない(PieceKind kind)
        {
            var board = new GameBoard(Config);
            var piece = Make(kind);
            board.Place(piece, new BoardPosition(3, 2));
            // 遮る駒をいくつか置き、途中で止まる場面も含める
            board.Place(Make(PieceKind.King, PlayerSide.Player2), new BoardPosition(3, 4));
            board.Place(Make(PieceKind.Pawn, PlayerSide.Player2), new BoardPosition(5, 4));
            board.Place(Make(PieceKind.Pawn, PlayerSide.Player2), new BoardPosition(1, 2));

            AssertQueryMatchesOptions(board, piece);

            // 一度動いたあと (ポーンの前の距離が変わる) も確かめる
            Assert.That(board.TryMoveTo(piece, new BoardPosition(2, 1)), Is.True);
            AssertQueryMatchesOptions(board, piece);
        }

        [TestCase(PieceKind.Pawn)]
        [TestCase(PieceKind.Knight)]
        [TestCase(PieceKind.Queen)]
        public void 一覧はバッファの前の中身を消してから書く(PieceKind kind)
        {
            var (board, piece) = Single(kind, 0, 0);
            var results = new List<MoveOption> { O(5, 5, 9) };

            MoveRules.For(kind).GetMoveOptions(board, piece, results);

            Assert.That(results, Is.EqualTo(Options(board, piece)));
        }

        [Test]
        public void 自分のいるマスは行き先にならない()
        {
            foreach (PieceKind kind in Enum.GetValues(typeof(PieceKind)))
            {
                var (board, piece) = Single(kind, 3, 3);
                Assert.That(MoveRules.For(kind).TryGetMoveCost(board, piece, new BoardPosition(3, 3), out _), Is.False, kind.ToString());
            }
        }

        [TestCase(PieceKind.Pawn)]
        [TestCase(PieceKind.Knight)]
        [TestCase(PieceKind.Rook)]
        public void 引数がnullや盤上にない駒は例外(PieceKind kind)
        {
            var rule = MoveRules.For(kind);
            var (board, piece) = Single(kind, 3, 3);
            var buffer = new List<MoveOption>();
            var outside = Make(kind);

            Assert.Throws<ArgumentNullException>(() => rule.GetMoveOptions(null, piece, buffer));
            Assert.Throws<ArgumentNullException>(() => rule.GetMoveOptions(board, null, buffer));
            Assert.Throws<ArgumentNullException>(() => rule.GetMoveOptions(board, piece, null));
            Assert.Throws<ArgumentException>(() => rule.GetMoveOptions(board, outside, buffer));
            Assert.Throws<ArgumentNullException>(() => rule.TryGetMoveCost(null, piece, default, out _));
            Assert.Throws<ArgumentNullException>(() => rule.TryGetMoveCost(board, null, default, out _));
            Assert.Throws<ArgumentException>(() => rule.TryGetMoveCost(board, outside, default, out _));
        }
    }
}
