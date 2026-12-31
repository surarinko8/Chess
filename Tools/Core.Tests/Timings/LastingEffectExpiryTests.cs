using Chess.Core.Cards;
using Chess.Core.Pieces;
using NUnit.Framework;
using static Chess.Core.Tests.Cards.LastingEffectMatches;

namespace Chess.Core.Tests.Timings
{
    /// <summary>
    /// しばらく続く効果 (CardPlayer.LastingEffects) が期限で消えることと、今かかっている効果を問い合わせられることのテスト (#110)
    /// 欄を書くのはカードの部品、期限で戻すのはタイミングの既定の処理 (docs/decisions/0024、0025)
    /// </summary>
    public class LastingEffectExpiryTests
    {
        /// <summary>カタログのカード</summary>
        private static Card Get(string id) => CardCatalog.Get(id);

        // ---- 期限 ----

        [Test]
        public void この手番の間の効果は使わなければ自分の手番の終わりに消える()
        {
            var ballista = Get(CardCatalog.RookBallista);
            var match = Start(PieceKind.Rook, (3, 1), PieceKind.King, (0, 7), new[] { ballista }, new Card[0]);
            var effects = match.GetPlayer(PlayerSide.Player1).LastingEffects;

            match.TryUseCard(PlayerSide.Player1, ballista);
            Assert.That(effects.AttackDamageBonus, Is.EqualTo(2));

            match.EndTurn(PlayerSide.Player1);

            Assert.That(effects.AttackDamageBonus, Is.EqualTo(0));
        }

        [Test]
        public void 相手の次の手番の効果は相手の手番の終わりに消え_使った人の手番の終わりでは消えない()
        {
            var veil = Get(CardCatalog.QueenFogVeil);
            var shackle = Get(CardCatalog.QueenLeadShackle);
            var match = Start(PieceKind.Queen, (3, 1), PieceKind.King, (0, 7), new[] { veil, shackle }, new Card[0]);
            var effects = match.GetPlayer(PlayerSide.Player2).LastingEffects;

            match.TryUseCard(PlayerSide.Player1, veil);
            match.TryUseCard(PlayerSide.Player1, shackle);
            match.EndTurn(PlayerSide.Player1);

            Assert.That(effects.DrawCostIncrease, Is.EqualTo(1));
            Assert.That(effects.LeadShackleCostPerSquare, Is.EqualTo(2));

            match.EndTurn(PlayerSide.Player2);

            Assert.That(effects.DrawCostIncrease, Is.EqualTo(0));
            Assert.That(effects.LeadShackleCostPerSquare, Is.EqualTo(0));
        }

        [Test]
        public void 次の自分の手番の終わりまでの効果は次の自分の手番の終わりに消える()
        {
            var smithy = Get(CardCatalog.KnightSmithy);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (0, 7), new[] { smithy }, new Card[0]);
            var effects = match.GetPlayer(PlayerSide.Player1).LastingEffects;

            match.TryUseCard(PlayerSide.Player1, smithy);
            Assert.That(effects.MoveSupportCostDiscount, Is.EqualTo(1));

            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);
            Assert.That(effects.MoveSupportCostDiscount, Is.EqualTo(1));

            match.EndTurn(PlayerSide.Player1);

            Assert.That(effects.MoveSupportCostDiscount, Is.EqualTo(0));
        }

        [Test]
        public void 次の自分の手番の終わりまでの効果を続けて使うと_重ならずに後から使った分の期限まで効く()
        {
            var smithy = Get(CardCatalog.KnightSmithy);
            // 手札の 2 枚を、1 手番目と 2 手番目に 1 枚ずつ使う
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (0, 7), new[] { smithy, smithy }, new Card[0]);
            var effects = match.GetPlayer(PlayerSide.Player1).LastingEffects;

            match.TryUseCard(PlayerSide.Player1, smithy);
            SkipRound(match);
            match.TryUseCard(PlayerSide.Player1, smithy);
            // 鍛冶場の蹄鉄は重ねがけできない効果 (ユーザーの判断、#110)
            Assert.That(effects.MoveSupportCostDiscount, Is.EqualTo(1));
            Assert.That(Active(match.GetPlayer(PlayerSide.Player1)), Is.EqualTo(new[]
            {
                new LastingEffect(LastingEffectKind.MoveSupportCostDiscount, 1, LastingEffectExpiry.OwnNextTurnEnd),
            }));

            SkipRound(match);
            Assert.That(effects.MoveSupportCostDiscount, Is.EqualTo(1));

            SkipRound(match);
            Assert.That(effects.MoveSupportCostDiscount, Is.EqualTo(0));
        }

        [Test]
        public void 次の相手の手番の終わりまでの効果は相手の手番の終わりに消える()
        {
            var bell = Get(CardCatalog.BishopBellTower);
            var match = Start(PieceKind.Bishop, (3, 1), PieceKind.King, (0, 7), new[] { bell }, new Card[0]);
            var effects = match.GetPlayer(PlayerSide.Player1).LastingEffects;

            match.TryUseCard(PlayerSide.Player1, bell);
            match.EndTurn(PlayerSide.Player1);
            Assert.That(effects.DamageReduction, Is.EqualTo(1));

            match.EndTurn(PlayerSide.Player2);

            Assert.That(effects.DamageReduction, Is.EqualTo(0));
        }

        [Test]
        public void 次の自分の手番に足すコストは次の自分の手番の始めに足して消える()
        {
            var treasury = Get(CardCatalog.KingTreasury);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { treasury }, new Card[0]);
            var effects = match.GetPlayer(PlayerSide.Player1).LastingEffects;

            match.TryUseCard(PlayerSide.Player1, treasury);
            match.EndTurn(PlayerSide.Player1);
            Assert.That(effects.NextTurnCostBonus, Is.EqualTo(2));

            match.EndTurn(PlayerSide.Player2);

            Assert.That(effects.NextTurnCostBonus, Is.EqualTo(0));
        }

        // ---- 問い合わせ ----

        [Test]
        public void 試合の始めは何もかかっていない()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new Card[0], new Card[0]);

            Assert.That(Active(match.GetPlayer(PlayerSide.Player1)), Is.Empty);
            Assert.That(Active(match.GetPlayer(PlayerSide.Player2)), Is.Empty);
        }

        [Test]
        public void 有利な効果を種類と量と期限で問い合わせられる()
        {
            var ballista = Get(CardCatalog.RookBallista);
            var smithy = Get(CardCatalog.KnightSmithy);
            var treasury = Get(CardCatalog.KingTreasury);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { treasury, smithy, ballista }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, ballista);
            match.TryUseCard(PlayerSide.Player1, smithy);
            match.TryUseCard(PlayerSide.Player1, treasury);

            Assert.That(Active(player), Is.EqualTo(new[]
            {
                new LastingEffect(LastingEffectKind.AttackDamageBonus, 2, LastingEffectExpiry.OwnTurnEnd),
                new LastingEffect(LastingEffectKind.MoveSupportCostDiscount, 1, LastingEffectExpiry.OwnNextTurnEnd),
                new LastingEffect(LastingEffectKind.NextTurnCostBonus, 2, LastingEffectExpiry.OwnTurnStart),
            }));
            Assert.That(Active(player).TrueForAll(e => !e.IsDebuff), Is.True);
            Assert.That(player.LastingEffects.HasDebuffs, Is.False);

            // 鍛冶場の蹄鉄の分は、自分の手番を 1 回終えると「自分の手番の終わりまで」になる
            match.EndTurn(PlayerSide.Player1);

            Assert.That(Active(player), Is.EqualTo(new[]
            {
                new LastingEffect(LastingEffectKind.MoveSupportCostDiscount, 1, LastingEffectExpiry.OwnTurnEnd),
                new LastingEffect(LastingEffectKind.NextTurnCostBonus, 2, LastingEffectExpiry.OwnTurnStart),
            }));
        }

        [Test]
        public void 不利な効果は不利な効果として問い合わせられる()
        {
            var bell = Get(CardCatalog.BishopBellTower);
            var veil = Get(CardCatalog.QueenFogVeil);
            var shackle = Get(CardCatalog.QueenLeadShackle);
            var match = Start(PieceKind.Queen, (3, 1), PieceKind.King, (0, 7), new[] { shackle, veil, bell }, new Card[0]);

            match.TryUseCard(PlayerSide.Player1, bell);
            match.TryUseCard(PlayerSide.Player1, veil);
            match.TryUseCard(PlayerSide.Player1, shackle);

            Assert.That(Active(match.GetPlayer(PlayerSide.Player1)), Is.EqualTo(new[]
            {
                new LastingEffect(LastingEffectKind.DamageReduction, 1, LastingEffectExpiry.OpponentTurnEnd),
            }));
            var opponentEffects = Active(match.GetPlayer(PlayerSide.Player2));
            Assert.That(opponentEffects, Is.EqualTo(new[]
            {
                new LastingEffect(LastingEffectKind.DrawCostIncrease, 1, LastingEffectExpiry.OwnTurnEnd),
                new LastingEffect(LastingEffectKind.LeadShackle, 2, LastingEffectExpiry.OwnTurnEnd),
            }));
            Assert.That(opponentEffects.TrueForAll(e => e.IsDebuff), Is.True);
            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.HasDebuffs, Is.True);
        }

        [Test]
        public void 罠で次の手番から効く効果は次の手番が来るまで次の手番のあいだの効果として問い合わせられる()
        {
            // 落とし穴は、罠に止まった人のその次の手番に効く (ユーザーの判断、#134、docs/decisions/0030 に書き足した)
            var pitfall = Get(CardCatalog.KnightPitfall);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (4, 6), new[] { pitfall }, new Card[0]);
            var victim = match.GetPlayer(PlayerSide.Player2);
            match.TryUseCard(PlayerSide.Player1, pitfall, new Chess.Core.Board.BoardPosition(4, 5));
            match.EndTurn(PlayerSide.Player1);

            match.TryMoveTo(PlayerSide.Player2, new Chess.Core.Board.BoardPosition(4, 5));

            Assert.That(Active(victim), Is.EqualTo(new[]
            {
                new LastingEffect(LastingEffectKind.MoveSupportBan, 1, LastingEffectExpiry.OwnNextTurn),
            }));
            Assert.That(victim.LastingEffects.MoveSupportBan, Is.EqualTo(0));
            Assert.That(victim.LastingEffects.HasDebuffs, Is.True);

            // 止まった手番が終わっても、次の手番の分は残る
            match.EndTurn(PlayerSide.Player2);

            Assert.That(Active(victim), Has.Count.EqualTo(1));

            match.EndTurn(PlayerSide.Player1);

            Assert.That(Active(victim), Is.EqualTo(new[]
            {
                new LastingEffect(LastingEffectKind.MoveSupportBan, 1, LastingEffectExpiry.OwnTurnEnd),
            }));
            Assert.That(victim.LastingEffects.MoveSupportBan, Is.EqualTo(1));

            match.EndTurn(PlayerSide.Player2);

            Assert.That(Active(victim), Is.Empty);
        }

        [Test]
        public void くくり罠で止まった効果は今の手番の終わりまでの効果として問い合わせられる()
        {
            var snare = Get(CardCatalog.CommonSnare);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (4, 6), new[] { snare }, new Card[0]);
            var victim = match.GetPlayer(PlayerSide.Player2);
            match.TryUseCard(PlayerSide.Player1, snare, new Chess.Core.Board.BoardPosition(4, 5));
            match.EndTurn(PlayerSide.Player1);

            match.TryMoveTo(PlayerSide.Player2, new Chess.Core.Board.BoardPosition(4, 5));

            Assert.That(Active(victim), Is.EqualTo(new[]
            {
                new LastingEffect(LastingEffectKind.MoveLock, 1, LastingEffectExpiry.CurrentTurnEnd),
            }));

            match.EndTurn(PlayerSide.Player2);

            Assert.That(Active(victim), Is.Empty);
        }

        // ---- 種類ごとの決まり ----

        [TestCase(LastingEffectKind.AttackDamageBonus, false, false)]
        [TestCase(LastingEffectKind.MoveSupportCostDiscount, false, false)]
        [TestCase(LastingEffectKind.DamageReduction, false, false)]
        [TestCase(LastingEffectKind.NextTurnCostBonus, false, true)]
        [TestCase(LastingEffectKind.DrawCostIncrease, true, true)]
        [TestCase(LastingEffectKind.LeadShackle, true, false)]
        [TestCase(LastingEffectKind.MoveLock, true, true)]
        [TestCase(LastingEffectKind.MoveSupportBan, true, true)]
        [TestCase(LastingEffectKind.MoveCostIncrease, true, true)]
        public void 種類ごとに不利な効果かと重ねがけできるかが決まっている(LastingEffectKind kind, bool debuff, bool stackable)
        {
            // ユーザーの判断 (#110): 基本は重ねがけできる 今のカードで重ならないのは、大弩の巻き上げ・騎士の挑戦状・鍛冶場の蹄鉄・祝福の鐘・鉛の足枷だけ
            // (ドローのコスト + は #135 で重なるに変えた、docs/decisions/0037)
            Assert.That(LastingEffects.IsDebuff(kind), Is.EqualTo(debuff));
            Assert.That(LastingEffects.IsStackable(kind), Is.EqualTo(stackable));
        }
    }
}
