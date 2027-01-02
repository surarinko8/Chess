using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Moves;
using Chess.Core.Pieces;
using NUnit.Framework;
using static Chess.Core.Tests.Cards.LastingEffectMatches;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// カタログに入れた、しばらく続く効果のカード 8 枚と、相手の手札を捨てさせるカード 1 枚 (仕様書「カード一覧」) の値と効果のテスト (#110)
    /// 期限が来たら消えることは LastingEffectExpiryTests で確かめる
    /// </summary>
    public class LastingEffectCardTests
    {
        /// <summary>体力の最大 (20)</summary>
        private static readonly int Max = LastingEffectMatches.Config.MaxHealth;

        /// <summary>カタログのカード</summary>
        private static Card Get(string id) => CardCatalog.Get(id);

        // ---- 値 ----

        [TestCase(CardCatalog.RookBallista, "大弩の巻き上げ", CardKind.Special, 1, DeckType.Rook)]
        [TestCase(CardCatalog.KnightGauntlet, "騎士の挑戦状", CardKind.Special, 1, DeckType.Knight)]
        [TestCase(CardCatalog.KnightSmithy, "鍛冶場の蹄鉄", CardKind.Special, 2, DeckType.Knight)]
        [TestCase(CardCatalog.BishopBellTower, "祝福の鐘", CardKind.Heal, 4, DeckType.Bishop)]
        [TestCase(CardCatalog.KingTreasury, "宝物庫の扉", CardKind.Special, 1, DeckType.King)]
        [TestCase(CardCatalog.QueenFogVeil, "霧の帳", CardKind.Special, 2, DeckType.Queen)]
        [TestCase(CardCatalog.QueenLeadShackle, "鉛の足枷", CardKind.Special, 2, DeckType.Queen)]
        [TestCase(CardCatalog.BishopCenser, "清めの香炉", CardKind.Special, 2, DeckType.Bishop)]
        [TestCase(CardCatalog.QueenRavenLetter, "鴉の密書", CardKind.Special, 3, DeckType.Queen)]
        [TestCase(CardCatalog.QueenPadlock, "女王の錠前", CardKind.Special, 4, DeckType.Queen)]
        public void 仕様書の名前と種類とコストとデッキタイプを持ち_行き先を選ばない(string id, string name, CardKind kind, int cost, DeckType deckType)
        {
            var card = Get(id);

            Assert.That(card.Name, Is.EqualTo(name));
            Assert.That(card.Kind, Is.EqualTo(kind));
            Assert.That(card.Cost, Is.EqualTo(cost));
            Assert.That(card.DeckType, Is.EqualTo(deckType));
            Assert.That(card.UsesDestination, Is.False);
            Assert.That(CardCatalog.Get(id), Is.SameAs(card));
        }

        // ---- 大弩の巻き上げ ----

        [Test]
        public void 大弩の巻き上げのあと最初に使う攻撃カードだけダメージが2増える()
        {
            var ballista = Get(CardCatalog.RookBallista);
            var ram = Get(CardCatalog.RookBatteringRam);
            // 破城槌は前方の縦一列にダメージ 3
            var match = Start(PieceKind.Rook, (3, 1), PieceKind.King, (3, 5), new[] { ram, ram, ballista }, new Card[0]);
            var enemy = match.GetPlayer(PlayerSide.Player2).Piece;

            Assert.That(match.TryUseCard(PlayerSide.Player1, ballista), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player1).LastingEffects.AttackDamageBonus, Is.EqualTo(2));
            match.TryUseCard(PlayerSide.Player1, ram);

            Assert.That(enemy.Health.Current, Is.EqualTo(Max - 5));
            Assert.That(match.GetPlayer(PlayerSide.Player1).LastingEffects.AttackDamageBonus, Is.EqualTo(0));

            match.TryUseCard(PlayerSide.Player1, ram);

            Assert.That(enemy.Health.Current, Is.EqualTo(Max - 5 - 3));
        }

        [Test]
        public void 大弩の巻き上げを2枚使っても重ならず次の攻撃カードのダメージは2増えるだけ()
        {
            // 次の攻撃 +2 は重ねがけできない効果 (ユーザーの判断、#110)
            var ballista = Get(CardCatalog.RookBallista);
            var ram = Get(CardCatalog.RookBatteringRam);
            var match = Start(PieceKind.Rook, (3, 1), PieceKind.King, (3, 5), new[] { ram, ballista, ballista }, new Card[0]);

            match.TryUseCard(PlayerSide.Player1, ballista);
            match.TryUseCard(PlayerSide.Player1, ballista);
            Assert.That(match.GetPlayer(PlayerSide.Player1).LastingEffects.AttackDamageBonus, Is.EqualTo(2));
            match.TryUseCard(PlayerSide.Player1, ram);

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 5));
        }

        [Test]
        public void 大弩の巻き上げのあとに騎士の挑戦状を使っても次の攻撃カードのダメージは2増えるだけ()
        {
            var ballista = Get(CardCatalog.RookBallista);
            var gauntlet = Get(CardCatalog.KnightGauntlet);
            var charge = Get(CardCatalog.KnightLeapingCharge);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (4, 5), new[] { charge, gauntlet, ballista }, new Card[0]);

            match.TryUseCard(PlayerSide.Player1, ballista);
            match.TryUseCard(PlayerSide.Player1, gauntlet);
            Assert.That(match.GetPlayer(PlayerSide.Player1).LastingEffects.AttackDamageBonus, Is.EqualTo(2));
            match.TryUseCard(PlayerSide.Player1, charge);

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 5));
        }

        [Test]
        public void 大弩の巻き上げは移動補助カードのダメージには効かず_次の攻撃カードまで残る()
        {
            // 攻城塔のダメージは移動補助カードのものなので「攻撃カードのダメージ +2」は効かない (docs/decisions/0028)
            var ballista = Get(CardCatalog.RookBallista);
            var siege = Get(CardCatalog.RookSiegeTower);
            var slits = Get(CardCatalog.RookArrowSlits);
            var match = Start(PieceKind.Rook, (3, 1), PieceKind.King, (4, 3), new[] { slits, siege, ballista }, new Card[0]);
            var enemy = match.GetPlayer(PlayerSide.Player2).Piece;

            match.TryUseCard(PlayerSide.Player1, ballista);
            // (3, 3) へ進むと、上下左右の隣の (4, 3) の相手にダメージ 3
            Assert.That(match.TryUseCard(PlayerSide.Player1, siege, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(enemy.Health.Current, Is.EqualTo(Max - 3));
            Assert.That(match.GetPlayer(PlayerSide.Player1).LastingEffects.AttackDamageBonus, Is.EqualTo(2));

            // 矢狭間の斉射は左右へ 2 マスずつにダメージ 2
            match.TryUseCard(PlayerSide.Player1, slits);

            Assert.That(enemy.Health.Current, Is.EqualTo(Max - 3 - 4));
        }

        [Test]
        public void 大弩の巻き上げは自分にも当たる攻撃では自分へのダメージにも足す()
        {
            // 範囲に入った駒にはすべて同じダメージを与える (仕様書「カードの種類」)
            var ballista = Get(CardCatalog.RookBallista);
            var trebuchet = Get(CardCatalog.RookTrebuchet);
            var match = Start(PieceKind.Rook, (3, 1), PieceKind.King, (4, 6), new[] { trebuchet, ballista }, new Card[0]);

            match.TryUseCard(PlayerSide.Player1, ballista);
            match.TryUseCard(PlayerSide.Player1, trebuchet);

            Assert.That(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current, Is.EqualTo(Max - 5));
            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 5));
        }

        [Test]
        public void 大弩の巻き上げは相手に当たらない攻撃カードを使っても消える()
        {
            var ballista = Get(CardCatalog.RookBallista);
            var ram = Get(CardCatalog.RookBatteringRam);
            var match = Start(PieceKind.Rook, (3, 1), PieceKind.King, (0, 7), new[] { ram, ballista }, new Card[0]);

            match.TryUseCard(PlayerSide.Player1, ballista);
            Assert.That(match.TryUseCard(PlayerSide.Player1, ram), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player1).LastingEffects.AttackDamageBonus, Is.EqualTo(0));
        }

        // ---- 騎士の挑戦状 ----

        [Test]
        public void 騎士の挑戦状は相手の駒がL字の位置にいれば1枚引いて次の攻撃カードのダメージが2増える()
        {
            var gauntlet = Get(CardCatalog.KnightGauntlet);
            var charge = Get(CardCatalog.KnightLeapingCharge);
            // 跳躍の突撃は L 字の 8 マスにダメージ 3
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (4, 5), new[] { charge, gauntlet }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, gauntlet), Is.EqualTo(MatchActionResult.Success));

            // 使った 1 枚の分だけ減り、1 枚引いて戻る
            Assert.That(player.HandCount, Is.EqualTo(3));
            Assert.That(player.LastingEffects.AttackDamageBonus, Is.EqualTo(2));

            match.TryUseCard(PlayerSide.Player1, charge);

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 5));
        }

        [Test]
        public void 騎士の挑戦状は相手の駒がL字の位置にいなければ1枚引くだけ()
        {
            var gauntlet = Get(CardCatalog.KnightGauntlet);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (3, 5), new[] { gauntlet }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, gauntlet), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.HandCount, Is.EqualTo(3));
            Assert.That(player.LastingEffects.AttackDamageBonus, Is.EqualTo(0));
        }

        // ---- 鍛冶場の蹄鉄 ----

        [Test]
        public void 鍛冶場の蹄鉄は1枚引き_使った手番と次の自分の手番の移動補助カードのコストが1減る()
        {
            var smithy = Get(CardCatalog.KnightSmithy);
            var pass = Get(CardCatalog.KnightMountainPass);
            // 手札は蹄鉄と峠越え 2 枚、蹄鉄で引くのも峠越え 残りのコストを比べるので、持ち越しのない駒 (キング) で使う
            var match = Start(PieceKind.King, (3, 3), PieceKind.King, (0, 7), new[] { pass, pass, pass, smithy }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, smithy);
            Assert.That(player.HandCount, Is.EqualTo(3));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 2));

            // 峠越えのコスト 1 が 0 になる
            Assert.That(match.TryUseCard(PlayerSide.Player1, pass, new BoardPosition(4, 5)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 2));

            SkipRound(match);
            Assert.That(match.TryUseCard(PlayerSide.Player1, pass, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost));

            SkipRound(match);
            Assert.That(match.TryUseCard(PlayerSide.Player1, pass, new BoardPosition(4, 5)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 1));
        }

        [Test]
        public void 鍛冶場の蹄鉄は移動補助カード以外のコストを変えない()
        {
            var smithy = Get(CardCatalog.KnightSmithy);
            var ballista = Get(CardCatalog.RookBallista);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (0, 7), new[] { ballista, smithy }, new Card[0]);

            match.TryUseCard(PlayerSide.Player1, smithy);
            match.TryUseCard(PlayerSide.Player1, ballista);

            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(TurnCost - 2 - 1));
        }

        [Test]
        public void 鍛冶場の蹄鉄は2枚使っても重ならず移動補助カードのコストは1減るだけで_0より下がらない()
        {
            var smithy = Get(CardCatalog.KnightSmithy);
            var retreat = Get(CardCatalog.KnightRetreat);
            var pass = Get(CardCatalog.KnightMountainPass);
            // 蹄鉄で引く 2 枚が退き駆けと峠越え
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (0, 7), new[] { pass, retreat, smithy, smithy, smithy }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, smithy);
            match.TryUseCard(PlayerSide.Player1, smithy);
            Assert.That(player.LastingEffects.MoveSupportCostDiscount, Is.EqualTo(1));

            // 退き駆けのコスト 2 が 1 に、峠越えのコスト 1 が 0 になる (マイナスにはならない)
            Assert.That(match.TryUseCard(PlayerSide.Player1, retreat, new BoardPosition(2, 1)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, pass, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 2 - 2 - 1));
        }

        // ---- 祝福の鐘 ----

        [Test]
        public void 祝福の鐘は体力を3回復し_次の相手の手番の終わりまで受けるダメージが1回ごとに1減る()
        {
            var bell = Get(CardCatalog.BishopBellTower);
            var ram = Get(CardCatalog.RookBatteringRam);
            // 2P のルークの破城槌は前方 (下) の縦一列にダメージ 3
            var match = Start(PieceKind.Bishop, (3, 1), PieceKind.Rook, (3, 5), new[] { bell }, new[] { ram, ram, ram });
            var self = match.GetPlayer(PlayerSide.Player1).Piece;
            self.Health.Damage(10);

            Assert.That(match.TryUseCard(PlayerSide.Player1, bell), Is.EqualTo(MatchActionResult.Success));
            Assert.That(self.Health.Current, Is.EqualTo(Max - 10 + 3));

            match.EndTurn(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player2, ram);
            match.TryUseCard(PlayerSide.Player2, ram);

            Assert.That(self.Health.Current, Is.EqualTo(Max - 10 + 3 - 2 - 2));

            SkipRound(match);
            match.TryUseCard(PlayerSide.Player2, ram);

            Assert.That(self.Health.Current, Is.EqualTo(Max - 10 + 3 - 2 - 2 - 3));
        }

        [Test]
        public void 祝福の鐘を使った手番に自分が受けるダメージも1減る()
        {
            var bell = Get(CardCatalog.BishopBellTower);
            var beacon = Get(CardCatalog.RookBeacon);
            var match = Start(PieceKind.Bishop, (3, 1), PieceKind.King, (0, 7), new[] { beacon, bell }, new Card[0]);
            var self = match.GetPlayer(PlayerSide.Player1).Piece;
            self.Health.Damage(5);

            match.TryUseCard(PlayerSide.Player1, bell);
            // 狼煙台は自分の駒に 2 ダメージ
            match.TryUseCard(PlayerSide.Player1, beacon);

            Assert.That(self.Health.Current, Is.EqualTo(Max - 5 + 3 - 1));
        }

        [Test]
        public void 祝福の鐘は2枚使っても重ならず受けるダメージは1減るだけ()
        {
            var bell = Get(CardCatalog.BishopBellTower);
            var ram = Get(CardCatalog.RookBatteringRam);
            var match = Start(PieceKind.Bishop, (3, 1), PieceKind.Rook, (3, 5), new[] { bell, bell }, new[] { ram });
            var self = match.GetPlayer(PlayerSide.Player1).Piece;

            match.TryUseCard(PlayerSide.Player1, bell);
            match.TryUseCard(PlayerSide.Player1, bell);
            Assert.That(match.GetPlayer(PlayerSide.Player1).LastingEffects.DamageReduction, Is.EqualTo(1));
            match.EndTurn(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player2, ram);

            Assert.That(self.Health.Current, Is.EqualTo(Max - 2));
        }

        [Test]
        public void 祝福の鐘は体力が満タンでも効果がないとは扱わない()
        {
            // 回復は起きなくても、ダメージを減らす効果は残るので、満タンの注意書き (HasNoEffect) の対象にしない
            var bell = (HealCard)Get(CardCatalog.BishopBellTower);
            var well = (HealCard)Get(CardCatalog.CommonVillageWell);
            var match = Start(PieceKind.Bishop, (3, 1), PieceKind.King, (0, 7), new Card[] { bell }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            var opponent = match.GetPlayer(PlayerSide.Player2);

            Assert.That(bell.HasNoEffect(new CardContext(bell, player, opponent, match.Board)), Is.False);
            Assert.That(bell.PreviewHealAmount(new CardContext(bell, player, opponent, match.Board)), Is.EqualTo(0));
            Assert.That(well.HasNoEffect(new CardContext(well, player, opponent, match.Board)), Is.True);
        }

        // ---- 宝物庫の扉 ----

        [Test]
        public void 宝物庫の扉は次の自分の手番に使えるコストを2増やす()
        {
            var treasury = Get(CardCatalog.KingTreasury);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { treasury }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, treasury);
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 1));

            SkipRound(match);
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost + 2));

            SkipRound(match);
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost));
        }

        [Test]
        public void 宝物庫の扉は1回の手番に1枚だけ使える()
        {
            var treasury = Get(CardCatalog.KingTreasury);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { treasury, treasury }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, treasury), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, treasury), Is.EqualTo(MatchActionResult.CannotApply));
        }

        [Test]
        public void 宝物庫の扉の分はナイトの持ち越しと合わせて足す()
        {
            // 補充 (持ち越しを含む) のあとのターン開始時に足すので、両方が入る
            var treasury = Get(CardCatalog.KingTreasury);
            var match = Start(PieceKind.Knight, (3, 1), PieceKind.King, (0, 7), new[] { treasury }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, treasury);
            SkipRound(match);

            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost + 1 + 2));
        }

        // ---- 霧の帳 ----

        [Test]
        public void 霧の帳は相手の次の手番のドローのコストを1枚ごとに1増やす()
        {
            var veil = Get(CardCatalog.QueenFogVeil);
            var match = Start(PieceKind.Queen, (3, 1), PieceKind.King, (0, 7), new[] { veil }, new Card[0]);
            var opponent = match.GetPlayer(PlayerSide.Player2);

            match.TryUseCard(PlayerSide.Player1, veil);
            // 使った人のドローは変わらない
            Assert.That(match.GetPlayer(PlayerSide.Player1).NextDrawCost, Is.EqualTo(1));
            match.EndTurn(PlayerSide.Player1);

            // 手札が 4 枚なので、1 枚使って 2 枚引けるようにする
            match.TryUseCard(PlayerSide.Player2, CardEffectTests.Filler);
            Assert.That(opponent.NextDrawCost, Is.EqualTo(2));
            Assert.That(match.TryDraw(PlayerSide.Player2), Is.EqualTo(MatchActionResult.Success));
            Assert.That(opponent.NextDrawCost, Is.EqualTo(3));
            Assert.That(match.TryDraw(PlayerSide.Player2), Is.EqualTo(MatchActionResult.Success));
            Assert.That(opponent.RemainingCost, Is.EqualTo(TurnCost - 2 - 3));

            SkipRound(match);
            Assert.That(opponent.NextDrawCost, Is.EqualTo(1));
        }

        [Test]
        public void 霧の帳は2枚使うと重なりドローのコストは2増える()
        {
            // #110 では重ならないとしていたが、#135 で重なる効果に変えた (ユーザーの判断、docs/decisions/0037)
            var veil = Get(CardCatalog.QueenFogVeil);
            var match = Start(PieceKind.Queen, (3, 1), PieceKind.King, (0, 7), new[] { veil, veil }, new Card[0]);

            match.TryUseCard(PlayerSide.Player1, veil);
            match.TryUseCard(PlayerSide.Player1, veil);
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.DrawCostIncrease, Is.EqualTo(2));
            Assert.That(match.GetPlayer(PlayerSide.Player2).NextDrawCost, Is.EqualTo(3));
        }

        // ---- 鉛の足枷 ----

        [Test]
        public void 鉛の足枷は相手の次の手番の通常の移動のコストを1マスにつき2にする()
        {
            var shackle = Get(CardCatalog.QueenLeadShackle);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.Queen, (3, 6), new[] { shackle }, new Card[0]);
            var opponent = match.GetPlayer(PlayerSide.Player2);

            match.TryUseCard(PlayerSide.Player1, shackle);
            match.EndTurn(PlayerSide.Player1);

            var options = new List<MoveOption>();
            match.GetMoveOptions(options);
            Assert.That(options.Single(o => o.Destination == new BoardPosition(3, 3)).Cost, Is.EqualTo(6));

            Assert.That(match.TryMoveTo(PlayerSide.Player2, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(opponent.RemainingCost, Is.EqualTo(TurnCost - 6));

            SkipRound(match);
            Assert.That(match.TryMoveTo(PlayerSide.Player2, new BoardPosition(3, 2)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(opponent.RemainingCost, Is.EqualTo(TurnCost - 1));
        }

        [Test]
        public void 鉛の足枷がかかったナイトの通常の移動のコストは1回につき3()
        {
            // ナイトは「1 マスにつき」ではなく「1 回につき」で払う駒なので、カードの文で 1 回につき 3 と決めた (ユーザーの判断、#110)
            var shackle = Get(CardCatalog.QueenLeadShackle);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.Knight, (3, 6), new[] { shackle }, new Card[0]);
            var opponent = match.GetPlayer(PlayerSide.Player2);

            match.TryUseCard(PlayerSide.Player1, shackle);
            match.EndTurn(PlayerSide.Player1);

            var options = new List<MoveOption>();
            match.GetMoveOptions(options);
            Assert.That(options.Select(o => o.Cost), Is.All.EqualTo(3));
            Assert.That(match.TryMoveTo(PlayerSide.Player2, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(opponent.RemainingCost, Is.EqualTo(TurnCost - 3));
        }

        [Test]
        public void 鉛の足枷は移動補助カードの移動には効かない()
        {
            var shackle = Get(CardCatalog.QueenLeadShackle);
            var ruts = Get(CardCatalog.RookIronRuts);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.Rook, (3, 6), new[] { shackle }, new[] { ruts });
            var opponent = match.GetPlayer(PlayerSide.Player2);

            match.TryUseCard(PlayerSide.Player1, shackle);
            match.EndTurn(PlayerSide.Player1);

            // 鉄の轍で 3 マス進んでも、払うのはカードのコスト 1 だけ
            Assert.That(match.TryUseCard(PlayerSide.Player2, ruts, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(opponent.RemainingCost, Is.EqualTo(TurnCost - 1));
        }

        [Test]
        public void 鉛の足枷がかかったポーンが一番手前の行から前に2マス進むコストは2マスぶんの4()
        {
            // Q-14 (ユーザーの判断、#110): 一番手前の行からの 2 マス (コスト 1) も、移動のコストを増やす効果では 2 マスぶんとして数える
            var shackle = Get(CardCatalog.QueenLeadShackle);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.Pawn, (3, 7), new[] { shackle }, new Card[0]);
            var opponent = match.GetPlayer(PlayerSide.Player2);

            match.TryUseCard(PlayerSide.Player1, shackle);
            match.EndTurn(PlayerSide.Player1);

            var options = new List<MoveOption>();
            match.GetMoveOptions(options);
            Assert.That(options.Single(o => o.Destination == new BoardPosition(3, 6)).Cost, Is.EqualTo(2));
            Assert.That(options.Single(o => o.Destination == new BoardPosition(3, 5)).Cost, Is.EqualTo(4));

            Assert.That(match.TryMoveTo(PlayerSide.Player2, new BoardPosition(3, 5)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(opponent.RemainingCost, Is.EqualTo(TurnCost - 4));
        }

        // ---- 清めの香炉 ----

        [Test]
        public void 清めの香炉は不利な効果を消して1枚引き_有利な効果は残す()
        {
            var veil = Get(CardCatalog.QueenFogVeil);
            var shackle = Get(CardCatalog.QueenLeadShackle);
            var bell = Get(CardCatalog.BishopBellTower);
            var censer = Get(CardCatalog.BishopCenser);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.Bishop, (3, 6), new[] { veil, shackle }, new[] { censer, bell });
            var opponent = match.GetPlayer(PlayerSide.Player2);

            match.TryUseCard(PlayerSide.Player1, veil);
            match.TryUseCard(PlayerSide.Player1, shackle);
            match.EndTurn(PlayerSide.Player1);
            Assert.That(opponent.LastingEffects.HasDebuffs, Is.True);

            match.TryUseCard(PlayerSide.Player2, bell);
            var handBefore = opponent.HandCount;
            Assert.That(match.TryUseCard(PlayerSide.Player2, censer), Is.EqualTo(MatchActionResult.Success));

            Assert.That(opponent.HandCount, Is.EqualTo(handBefore));
            Assert.That(opponent.LastingEffects.HasDebuffs, Is.False);
            Assert.That(opponent.LastingEffects.DrawCostIncrease, Is.EqualTo(0));
            Assert.That(opponent.LastingEffects.LeadShackleCostPerSquare, Is.EqualTo(0));
            Assert.That(opponent.NextDrawCost, Is.EqualTo(1));
            // ビショップが斜めに 1 マス動くコストは 1 に戻る
            Assert.That(match.TryMoveTo(PlayerSide.Player2, new BoardPosition(2, 5)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(opponent.RemainingCost, Is.EqualTo(TurnCost - 4 - 2 - 1));
            // 有利な効果 (祝福の鐘のダメージ -1) は消さない
            Assert.That(opponent.LastingEffects.DamageReduction, Is.EqualTo(1));
        }

        [Test]
        public void 清めの香炉はだれがかけたかに関係なく自分にかかっている不利な効果を消す()
        {
            // 自分で自分のドローのコストを重くするカード (今のカード一覧にはない) でかけた不利な効果も消える (ユーザーの判断、#110)
            var selfVeil = new SpecialCard("自分にかける霧", 0, DeckType.Common, new CardEffect[]
            {
                new AddLastingEffect(LastingEffectKind.DrawCostIncrease, 1, LastingEffectTarget.User),
            });
            var censer = Get(CardCatalog.BishopCenser);
            var match = Start(PieceKind.Bishop, (3, 1), PieceKind.King, (0, 7), new[] { censer, selfVeil }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, selfVeil);
            Assert.That(player.NextDrawCost, Is.EqualTo(2));
            match.TryUseCard(PlayerSide.Player1, censer);

            Assert.That(player.LastingEffects.HasDebuffs, Is.False);
            Assert.That(player.NextDrawCost, Is.EqualTo(1));
        }

        [Test]
        public void 清めの香炉は消す効果がなくても使えて1枚引く()
        {
            var censer = Get(CardCatalog.BishopCenser);
            var match = Start(PieceKind.Bishop, (3, 1), PieceKind.King, (0, 7), new[] { censer }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, censer), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.HandCount, Is.EqualTo(3));
        }

        // ---- 女王の錠前 ----

        [Test]
        public void 女王の錠前のあと相手は次の手番に移動補助カードを使えず_その次の手番からは使える()
        {
            var padlock = Get(CardCatalog.QueenPadlock);
            var ferry = Get(CardCatalog.CommonFerry);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (4, 7), new[] { padlock }, new[] { ferry, ferry, ferry });
            var opponent = match.GetPlayer(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, padlock), Is.EqualTo(MatchActionResult.Success));
            Assert.That(opponent.LastingEffects.MoveSupportBan, Is.EqualTo(1));
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player2, ferry, new BoardPosition(4, 5)), Is.EqualTo(MatchActionResult.CannotApply));
            match.EndTurn(PlayerSide.Player2);
            match.EndTurn(PlayerSide.Player1);

            Assert.That(opponent.LastingEffects.MoveSupportBan, Is.EqualTo(0));
            Assert.That(match.TryUseCard(PlayerSide.Player2, ferry, new BoardPosition(4, 5)), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 女王の錠前は相手が清めの香炉で消せて_消したあとは移動補助カードを使える()
        {
            var padlock = Get(CardCatalog.QueenPadlock);
            var ferry = Get(CardCatalog.CommonFerry);
            var censer = Get(CardCatalog.BishopCenser);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.Bishop, (3, 6), new[] { padlock }, new[] { censer, ferry, ferry });
            var opponent = match.GetPlayer(PlayerSide.Player2);

            match.TryUseCard(PlayerSide.Player1, padlock);
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player2, ferry, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(match.TryUseCard(PlayerSide.Player2, censer), Is.EqualTo(MatchActionResult.Success));

            Assert.That(opponent.LastingEffects.MoveSupportBan, Is.EqualTo(0));
            Assert.That(match.TryUseCard(PlayerSide.Player2, ferry, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 女王の錠前は重ねがけでき_自分の手番では自分は移動補助カードを使える()
        {
            var padlock = Get(CardCatalog.QueenPadlock);
            var ferry = Get(CardCatalog.CommonFerry);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (4, 7), new[] { padlock, padlock, ferry }, new Card[0]);

            match.TryUseCard(PlayerSide.Player1, padlock);
            match.TryUseCard(PlayerSide.Player1, padlock);

            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.MoveSupportBan, Is.EqualTo(2));
            Assert.That(match.TryUseCard(PlayerSide.Player1, ferry, new BoardPosition(0, 2)), Is.EqualTo(MatchActionResult.Success));
        }

        // ---- 鴉の密書 ----

        [Test]
        public void 鴉の密書は相手の手札から乱数で選んだ1枚を捨て札にする()
        {
            var raven = Get(CardCatalog.QueenRavenLetter);
            var a = Get(CardCatalog.CommonVillageWell);
            var b = Get(CardCatalog.RookBeacon);
            var c = Get(CardCatalog.CommonBalanceScale);
            var d = Get(CardCatalog.KingPavilion);
            // 2P は上から d, c, b, a の順に引くので、手札は [d, c, b, a] 乱数が 1 を返すと 2 番目の c を捨てる
            var match = Start(PieceKind.Queen, (3, 1), PieceKind.King, (0, 7), new[] { raven }, new[] { a, b, c, d },
                effectRandom: new FixedRandom(1));
            var opponent = match.GetPlayer(PlayerSide.Player2);
            Assert.That(opponent.Hand, Is.EqualTo(new[] { d, c, b, a }));

            Assert.That(match.TryUseCard(PlayerSide.Player1, raven), Is.EqualTo(MatchActionResult.Success));

            Assert.That(opponent.Hand, Is.EqualTo(new[] { d, b, a }));
            Assert.That(opponent.DiscardCount, Is.EqualTo(1));
        }

        [Test]
        public void 鴉の密書は相手の手札が空でも使え_何も起きない()
        {
            // 効果が何も起きないとわかっているカードも使える (ユーザーの判断、docs/decisions/0024)
            var raven = Get(CardCatalog.QueenRavenLetter);
            var match = Start(PieceKind.Queen, (3, 1), PieceKind.King, (0, 7), new[] { raven }, new Card[0],
                effectRandom: new FixedRandom(0), fillers: 0);
            var opponent = match.GetPlayer(PlayerSide.Player2);
            Assert.That(opponent.HandCount, Is.EqualTo(0));

            Assert.That(match.TryUseCard(PlayerSide.Player1, raven), Is.EqualTo(MatchActionResult.Success));

            Assert.That(opponent.DiscardCount, Is.EqualTo(0));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(TurnCost - 3));
        }
    }
}
