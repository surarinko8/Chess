using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using NUnit.Framework;
using static Chess.Core.Tests.Cards.LastingEffectMatches;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// 王の賭け (仕様書「カード一覧」) のテスト (#136、docs/decisions/0036)
    /// 体力はダメージではなく直接半分 (切り捨て) にし、1 より下にしない 1 試合に 1 枚しか使えない
    /// 攻撃カードのダメージ +2 は、今の「次の攻撃 +2」と同じ決まりで、試合の終わりまで残る (ユーザーの判断)
    /// </summary>
    public class AllInCardTests
    {
        /// <summary>体力の最大 (20)</summary>
        private static readonly int Max = LastingEffectMatches.Config.MaxHealth;

        /// <summary>王の賭け</summary>
        private static Card AllIn => CardCatalog.Get(CardCatalog.KingAllIn);

        /// <summary>破城槌 (前方の縦一列にダメージ 3)</summary>
        private static Card Ram => CardCatalog.Get(CardCatalog.RookBatteringRam);

        [Test]
        public void 仕様書の名前と種類とコストとデッキタイプを持つ()
        {
            var card = AllIn;

            Assert.That(card.Name, Is.EqualTo("王の賭け"));
            Assert.That(card.Kind, Is.EqualTo(CardKind.Special));
            Assert.That(card.Cost, Is.EqualTo(5));
            Assert.That(card.DeckType, Is.EqualTo(DeckType.King));
            Assert.That(card.UsesDestination, Is.False);
        }

        [Test]
        public void 王の賭けは自分の駒の体力を半分にし_一番低くなった体力にも記録する()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (3, 5), new[] { AllIn }, new Card[0]);
            var health = match.GetPlayer(PlayerSide.Player1).Piece.Health;

            Assert.That(match.TryUseCard(PlayerSide.Player1, AllIn), Is.EqualTo(MatchActionResult.Success));

            Assert.That(health.Current, Is.EqualTo(Max / 2));
            Assert.That(health.Lowest, Is.EqualTo(Max / 2));
        }

        [TestCase(15, 7)]
        [TestCase(3, 1)]
        [TestCase(2, 1)]
        [TestCase(1, 1)]
        public void 王の賭けの半分は切り捨てで_1より下にしない(int before, int after)
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (3, 5), new[] { AllIn }, new Card[0]);
            var health = match.GetPlayer(PlayerSide.Player1).Piece.Health;
            health.Damage(Max - before);

            match.TryUseCard(PlayerSide.Player1, AllIn);

            Assert.That(health.Current, Is.EqualTo(after));
            Assert.That(match.IsOver, Is.False);
        }

        [Test]
        public void 体力が0の駒は半分にしても0のまま()
        {
            var health = new Chess.Core.Health.PieceHealth(LastingEffectMatches.Config);
            health.Damage(Max);

            health.Halve();

            Assert.That(health.Current, Is.EqualTo(0));
            Assert.That(health.Lowest, Is.EqualTo(0));
        }

        [Test]
        public void 回復したあと半分にしても一番低くなった体力は前の最低値のまま()
        {
            // 20 → 4 (最低 4) → 回復で 14 → 半分で 7 最低値は 4 のまま
            var health = new Chess.Core.Health.PieceHealth(LastingEffectMatches.Config);
            health.Damage(16);
            health.Heal(10);

            health.Halve();

            Assert.That(health.Current, Is.EqualTo(7));
            Assert.That(health.Lowest, Is.EqualTo(4));
        }

        [Test]
        public void 王の賭けは各プレイヤーが1試合に1枚ずつ使える()
        {
            // 「1試合に1枚」は各プレイヤーごと (ユーザーの判断、#136)
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (3, 5), new[] { AllIn }, new[] { AllIn });
            Assert.That(match.TryUseCard(PlayerSide.Player1, AllIn), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player2, AllIn), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max / 2));
        }

        [Test]
        public void 王の賭けで半分にするのはダメージではなく祝福の鐘で減らない()
        {
            var bell = CardCatalog.Get(CardCatalog.BishopBellTower);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (3, 5), new[] { AllIn, bell }, new Card[0]);
            var health = match.GetPlayer(PlayerSide.Player1).Piece.Health;
            match.TryUseCard(PlayerSide.Player1, bell);

            match.TryUseCard(PlayerSide.Player1, AllIn);

            Assert.That(health.Current, Is.EqualTo(Max / 2));
        }

        [Test]
        public void 王の賭けは1試合に1枚しか使えない()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (3, 5), new[] { AllIn, AllIn }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player1, AllIn), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.TryUseCard(PlayerSide.Player1, AllIn), Is.EqualTo(MatchActionResult.CannotApply));
            SkipRound(match);
            Assert.That(match.CheckUseCard(PlayerSide.Player1, AllIn), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryUseCard(PlayerSide.Player1, AllIn), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max / 2));
            Assert.That(player.HasUsedOncePerMatch(AllIn), Is.True);
            Assert.That(match.GetPlayer(PlayerSide.Player2).HasUsedOncePerMatch(AllIn), Is.False);
        }

        [Test]
        public void 王の賭けのあとは試合のあいだ攻撃カードのダメージが2増える()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (3, 5), new[] { Ram, Ram, AllIn }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            var enemy = match.GetPlayer(PlayerSide.Player2).Piece;
            match.TryUseCard(PlayerSide.Player1, AllIn);

            match.TryUseCard(PlayerSide.Player1, Ram);
            Assert.That(enemy.Health.Current, Is.EqualTo(Max - 5));
            SkipRound(match);
            SkipRound(match);
            match.TryUseCard(PlayerSide.Player1, Ram);

            Assert.That(enemy.Health.Current, Is.EqualTo(Max - 5 - 5));
            Assert.That(Active(player), Is.EqualTo(new[] { new LastingEffect(LastingEffectKind.MatchAttackDamageBonus, 2, LastingEffectExpiry.MatchEnd) }));
            Assert.That(LastingEffects.IsDebuff(LastingEffectKind.MatchAttackDamageBonus), Is.False);
            Assert.That(LastingEffects.IsStackable(LastingEffectKind.MatchAttackDamageBonus), Is.True);
        }

        [Test]
        public void 王の賭けの2は大弩の巻き上げと足して4になる()
        {
            var ballista = CardCatalog.Get(CardCatalog.RookBallista);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (3, 5), new[] { Ram, ballista, AllIn }, new Card[0]);
            var enemy = match.GetPlayer(PlayerSide.Player2).Piece;
            match.TryUseCard(PlayerSide.Player1, AllIn);
            match.TryUseCard(PlayerSide.Player1, ballista);

            match.TryUseCard(PlayerSide.Player1, Ram);

            Assert.That(enemy.Health.Current, Is.EqualTo(Max - 3 - 4));
        }

        [TestCase(CardCatalog.RookBatteringRam, 3, 5, 3 + 2 - 1)]
        [TestCase(CardCatalog.BishopLitany, 5, 3, 0 + 2 - 1)]
        public void 王の賭けの2と朝霧の1は足し引きしてから最後に0で切る(string attackId, int enemyX, int enemyY, int expectedDamage)
        {
            // 既定の一覧では朝霧の -1 (AttackDamageReductionRule) が王の賭けの +2 (MatchAttackDamageBonusRule) より前に並ぶ
            // 途中で 0 に切ると、元のダメージ 0 の祈りの数珠は 0 - 1 → 0 → +2 で 2 になってしまう 最後に切るので並びによらず 1 になる (docs/decisions/0025 の 2-A)
            var attack = CardCatalog.Get(attackId);
            var fog = CardCatalog.Get(CardCatalog.CommonMorningFog);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (enemyX, enemyY), new[] { attack, AllIn }, new[] { fog });
            var enemy = match.GetPlayer(PlayerSide.Player2).Piece;
            match.TryUseCard(PlayerSide.Player1, AllIn);
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player2, fog), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, attack), Is.EqualTo(MatchActionResult.Success));

            Assert.That(enemy.Health.Current, Is.EqualTo(Max - expectedDamage));
        }

        [Test]
        public void 王の賭けの2は元のダメージが0の攻撃にも足す()
        {
            // 祈りの数珠は回復した回数と同じダメージ (0 回なら 0) 斜め 4 方向へ 2 マスずつ
            var litany = CardCatalog.Get(CardCatalog.BishopLitany);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (5, 3), new[] { litany, AllIn }, new Card[0]);
            var enemy = match.GetPlayer(PlayerSide.Player2).Piece;
            match.TryUseCard(PlayerSide.Player1, AllIn);

            match.TryUseCard(PlayerSide.Player1, litany);

            Assert.That(enemy.Health.Current, Is.EqualTo(Max - 2));
        }

        [Test]
        public void 王の賭けの2は自分にも当たる攻撃の自分の分にも足す()
        {
            // 祝祭の花火は盤のすべてのマスにダメージ 5、自分にも当たる コストが 7 なので次の手番に使う
            var fireworks = CardCatalog.Get(CardCatalog.KingFireworks);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (3, 5), new[] { fireworks, AllIn }, new Card[0]);
            var self = match.GetPlayer(PlayerSide.Player1).Piece;
            var enemy = match.GetPlayer(PlayerSide.Player2).Piece;
            match.TryUseCard(PlayerSide.Player1, AllIn);
            SkipRound(match);

            match.TryUseCard(PlayerSide.Player1, fireworks);

            Assert.That(self.Health.Current, Is.EqualTo(Max / 2 - 7));
            Assert.That(enemy.Health.Current, Is.EqualTo(Max - 7));
        }

        [Test]
        public void 王の賭けの2は移動補助カードのダメージには足さない()
        {
            // 攻城塔のダメージは移動補助カードのもの (docs/decisions/0028)
            var siege = CardCatalog.Get(CardCatalog.RookSiegeTower);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (4, 3), new[] { siege, AllIn }, new Card[0]);
            var enemy = match.GetPlayer(PlayerSide.Player2).Piece;
            match.TryUseCard(PlayerSide.Player1, AllIn);

            Assert.That(match.TryUseCard(PlayerSide.Player1, siege, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(enemy.Health.Current, Is.EqualTo(Max - 3));
        }

        [Test]
        public void 王の賭けの2は罠のダメージには足さず_罠は半分にした体力から減らす()
        {
            // 罠のダメージのもとは特殊カード (落とし穴) で、攻撃カードのダメージではない (#134 と #136 の関わり)
            var pitfall = CardCatalog.Get(CardCatalog.KnightPitfall);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (4, 7), new[] { pitfall, AllIn }, new[] { AllIn });
            var self = match.GetPlayer(PlayerSide.Player1).Piece;
            var enemy = match.GetPlayer(PlayerSide.Player2).Piece;
            Assert.That(match.TryUseCard(PlayerSide.Player1, AllIn), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, pitfall, new BoardPosition(4, 5)), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player1);
            // 相手も王の賭けで体力を半分にしてから、落とし穴に止まる
            Assert.That(match.TryUseCard(PlayerSide.Player2, AllIn), Is.EqualTo(MatchActionResult.Success));
            match.TryMoveTo(PlayerSide.Player2, new BoardPosition(4, 6));

            Assert.That(match.TryMoveTo(PlayerSide.Player2, new BoardPosition(4, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(enemy.Health.Current, Is.EqualTo(Max / 2 - 3));
            Assert.That(enemy.Health.Lowest, Is.EqualTo(Max / 2 - 3));
            Assert.That(self.Health.Current, Is.EqualTo(Max / 2));
        }

        [Test]
        public void 王の賭けの2は清めの香炉で消えない()
        {
            var censer = CardCatalog.Get(CardCatalog.BishopCenser);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (3, 5), new[] { censer, AllIn }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, AllIn);

            match.TryUseCard(PlayerSide.Player1, censer);

            Assert.That(player.LastingEffects.MatchAttackDamageBonus, Is.EqualTo(2));
        }
    }
}
