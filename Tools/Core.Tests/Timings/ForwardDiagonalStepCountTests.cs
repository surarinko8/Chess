using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using NUnit.Framework;
using static Chess.Core.Tests.Cards.LastingEffectMatches;

namespace Chess.Core.Tests.Timings
{
    /// <summary>
    /// この試合で自分の駒が斜め前に 1 マス動いた回数の欄 (CardPlayer.ForwardDiagonalSteps) のテスト (行軍の刻み目のため、#120)
    /// 移動終了時の既定の処理が数える 通常の移動もカードによる移動も数え、千鳥足の行軍は 2 回とも数える (ユーザーの判断、仕様書)
    /// </summary>
    public class ForwardDiagonalStepCountTests
    {
        /// <summary>斜めの抜け道 (斜めに 1 マス移動する) 斜め前にも斜め後ろにも動ける</summary>
        private static Card HiddenPath => CardCatalog.Get(CardCatalog.CommonHiddenPath);

        /// <summary>行軍の太鼓 (斜め前の左か右へ 1 マス進み、1 枚引く)</summary>
        private static Card WarDrum => CardCatalog.Get(CardCatalog.PawnWarDrum);

        /// <summary>千鳥足の行軍 (斜め前へ 1 マス進み、続けてもう一度進んでよい)</summary>
        private static Card Zigzag => CardCatalog.Get(CardCatalog.PawnZigzagMarch);

        [Test]
        public void 試合の始めは0()
        {
            var match = Start(PieceKind.Pawn, (3, 1), PieceKind.King, (3, 6), new Card[0], new Card[0]);

            Assert.That(match.GetPlayer(PlayerSide.Player1).ForwardDiagonalSteps, Is.EqualTo(0));
            Assert.That(match.GetPlayer(PlayerSide.Player2).ForwardDiagonalSteps, Is.EqualTo(0));
        }

        [Test]
        public void 移動補助カードで斜め前に1マス動くと動いた駒の持ち主の回数が増える()
        {
            var match = Start(PieceKind.Pawn, (3, 1), PieceKind.King, (3, 6), new[] { WarDrum }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, WarDrum, new BoardPosition(4, 2)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player1).ForwardDiagonalSteps, Is.EqualTo(1));
            Assert.That(match.GetPlayer(PlayerSide.Player2).ForwardDiagonalSteps, Is.EqualTo(0));
        }

        [Test]
        public void 千鳥足の行軍は2回とも数える()
        {
            var match = Start(PieceKind.Pawn, (3, 1), PieceKind.King, (7, 7), new[] { Zigzag }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 2)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player1).ForwardDiagonalSteps, Is.EqualTo(1));
            Assert.That(match.TryFollowUpMove(PlayerSide.Player1, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player1).ForwardDiagonalSteps, Is.EqualTo(2));
        }

        [Test]
        public void 通常の移動でも斜め前に1マスなら数える()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (3, 6), new Card[0], new Card[0]);

            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(2, 2)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player1).ForwardDiagonalSteps, Is.EqualTo(1));
        }

        [TestCase(3, 2)]
        [TestCase(4, 1)]
        [TestCase(4, 0)]
        [TestCase(3, 0)]
        public void 前_横_斜め後ろ_後ろへの1マスは数えない(int x, int y)
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (3, 6), new Card[0], new Card[0]);

            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(x, y)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player1).ForwardDiagonalSteps, Is.EqualTo(0));
        }

        [Test]
        public void 斜め前に2マスの移動は数えない()
        {
            var match = Start(PieceKind.Queen, (3, 1), PieceKind.King, (7, 7), new Card[0], new Card[0]);

            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(5, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player1).ForwardDiagonalSteps, Is.EqualTo(0));
        }

        [Test]
        public void 二Pの斜め前は盤の下向きで数える()
        {
            // 2P の前方は盤の下向き (Y が減る向き) なので、(3, 6) から (2, 5) が斜め前、(2, 7) は斜め後ろ
            var match = Start(PieceKind.King, (3, 1), PieceKind.Pawn, (3, 6), new Card[0], new[] { HiddenPath, HiddenPath });
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player2, HiddenPath, new BoardPosition(2, 7)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player2).ForwardDiagonalSteps, Is.EqualTo(0));
            Assert.That(match.TryUseCard(PlayerSide.Player2, HiddenPath, new BoardPosition(1, 6)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).ForwardDiagonalSteps, Is.EqualTo(1));
        }

        [Test]
        public void 手番が変わっても試合のあいだ残る()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (3, 6), new Card[0], new Card[0]);
            match.TryMoveTo(PlayerSide.Player1, new BoardPosition(4, 2));
            SkipRound(match);
            match.TryMoveTo(PlayerSide.Player1, new BoardPosition(5, 3));
            SkipRound(match);

            Assert.That(match.GetPlayer(PlayerSide.Player1).ForwardDiagonalSteps, Is.EqualTo(2));
        }
    }
}
