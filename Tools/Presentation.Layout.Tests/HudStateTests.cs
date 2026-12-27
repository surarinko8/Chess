using System;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>対戦中の常時表示の値と文字列 (<see cref="HudState"/>) のテスト (Issue #81)。</summary>
    public class HudStateTests
    {
        private GameConfig config;
        private Piece mine;
        private Piece enemy;
        private Match<Card> match;

        [SetUp]
        public void SetUp()
        {
            config = GameConfig.Standard;
            var board = new GameBoard(config);
            mine = new Piece(PieceKind.King, PlayerSide.Player1, config);
            enemy = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            board.Place(mine, new BoardPosition(3, 0));
            board.Place(enemy, new BoardPosition(4, 7));
            match = new Match<Card>(config, board, mine, enemy, Deck(), Deck(), new FixedCostSupply(3), PlayerSide.Player1);
            match.Start();
        }

        /// <summary>回復カードだけの山札。</summary>
        private static DeckPile<Card> Deck()
        {
            var heal = new HealCard("回復", 2, DeckType.Common, 1);
            return new DeckPile<Card>(Enumerable.Repeat<Card>(heal, 10), new Random(1));
        }

        [Test]
        public void 手番は先攻なら白で表示される()
        {
            Assert.That(HudState.From(match).ActiveText(), Is.EqualTo("手番: 1P (白)"));
        }

        [Test]
        public void 手番を終えると後攻の黒の手番になる()
        {
            match.EndTurn(PlayerSide.Player1);
            Assert.That(HudState.From(match).ActiveText(), Is.EqualTo("手番: 2P (黒)"));
        }

        [Test]
        public void ターン数は最終ターンを設定から読んで表示される()
        {
            Assert.That(HudState.From(match).TurnText(), Is.EqualTo($"ターン 1 / {config.DrawTurnLimit}"));
        }

        [Test]
        public void 両者が1回ずつ手番を行うとターン数が進む()
        {
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);
            Assert.That(HudState.From(match).Turn, Is.EqualTo(2));
        }

        [Test]
        public void コストは手番の人の残りが表示され移動で減る()
        {
            Assert.That(HudState.From(match).CostText(), Is.EqualTo("コスト 3"));
            // 1P の駒はキングで、上に1マス進める (移動のコストは1マスにつき1)
            Assert.That(match.TryMove(PlayerSide.Player1, Direction.Up), Is.EqualTo(MatchActionResult.Success));
            Assert.That(HudState.From(match).CostText(), Is.EqualTo("コスト 2"));
        }

        [Test]
        public void 体力は両方の駒の現在値と上限が表示される()
        {
            HudState state = HudState.From(match);
            Assert.That(state.HealthText(PlayerSide.Player1), Is.EqualTo($"1P 体力 {config.MaxHealth} / {config.MaxHealth}"));
            Assert.That(state.HealthText(PlayerSide.Player2), Is.EqualTo($"2P 体力 {config.MaxHealth} / {config.MaxHealth}"));
        }

        [Test]
        public void ダメージのあとに体力の表示が変わる()
        {
            enemy.Health.Damage(2);
            Assert.That(HudState.From(match).HealthText(PlayerSide.Player2), Is.EqualTo($"2P 体力 {config.MaxHealth - 2} / {config.MaxHealth}"));
        }

        [Test]
        public void 値が同じなら等しく変わったら等しくない()
        {
            HudState before = HudState.From(match);
            Assert.That(HudState.From(match), Is.EqualTo(before));
            Assert.That(HudState.From(match).GetHashCode(), Is.EqualTo(before.GetHashCode()));
            mine.Health.Damage(1);
            Assert.That(HudState.From(match), Is.Not.EqualTo(before));
        }

        [Test]
        public void 試合がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => HudState.From(null));
        }
    }
}
