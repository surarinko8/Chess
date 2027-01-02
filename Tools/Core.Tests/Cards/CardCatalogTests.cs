using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    /// <summary>カードの ID からカードを引くカタログ (CardCatalog) と、入れたカードの効果のテスト (#107、仕様書「カード一覧」)</summary>
    public class CardCatalogTests
    {
        private static readonly GameConfig Config = GameConfig.Standard;

        private static Card Filler => CardEffectTests.Filler;

        private Piece _piece1;
        private Piece _piece2;

        /// <summary>1P (キング) が先攻の試合を始める 山札はシャッフルせず末尾から配る (1P は末尾 3 枚、2P は末尾 4 枚)</summary>
        private Match<Card> MakeStarted(IEnumerable<Card> deck1, IEnumerable<Card> deck2, int cost = 10)
        {
            var board = new GameBoard(Config);
            _piece1 = new Piece(PieceKind.King, PlayerSide.Player1, Config);
            _piece2 = new Piece(PieceKind.Queen, PlayerSide.Player2, Config);
            board.Place(_piece1, new BoardPosition(3, 0));
            board.Place(_piece2, new BoardPosition(3, 7));
            var match = new Match<Card>(Config, board, _piece1, _piece2,
                new DeckPile<Card>(deck1, new CardEffectTests.NoShuffleRandom()),
                new DeckPile<Card>(deck2, new CardEffectTests.NoShuffleRandom()),
                new FixedCostSupply(cost), PlayerSide.Player1);
            match.Start();
            return match;
        }

        private static IEnumerable<Card> Fillers(int count) => Enumerable.Repeat(Filler, count);

        /// <summary>失敗した操作で変わってはいけない値をまとめて取る</summary>
        private static (int Cost, int Hand, int Deck, int Discard) Snapshot(PlayerState<Card> player)
        {
            return (player.RemainingCost, player.Hand.Count, player.DeckCount, player.DiscardCount);
        }

        // ---- カタログ ----

        [TestCase("common-village-well", "村の井戸", CardKind.Heal, 1, DeckType.Common)]
        [TestCase("king-pavilion", "王の祝宴", CardKind.Special, 6, DeckType.King)]
        [TestCase("rook-beacon", "狼煙台", CardKind.Special, 0, DeckType.Rook)]
        [TestCase("common-balance-scale", "公平の天秤", CardKind.Special, 2, DeckType.Common)]
        public void IDから仕様書のカード一覧どおりのカードを作れる(string id, string name, CardKind kind, int cost, DeckType deckType)
        {
            var card = CardCatalog.Get(id);

            Assert.That(card.Name, Is.EqualTo(name));
            Assert.That(card.Kind, Is.EqualTo(kind));
            Assert.That(card.Cost, Is.EqualTo(cost));
            Assert.That(card.DeckType, Is.EqualTo(deckType));
            Assert.That(CardCatalog.TryGet(id, out var found), Is.True);
            Assert.That(found, Is.SameAs(card));
        }

        [Test]
        public void IDの一覧は入れた67枚()
        {
            Assert.That(CardCatalog.Ids, Is.EquivalentTo(new[]
            {
                CardCatalog.CommonVillageWell, CardCatalog.KingPavilion, CardCatalog.RookBeacon, CardCatalog.CommonBalanceScale,
                // 攻撃カード (#108)
                CardCatalog.KnightForkRoad, CardCatalog.KnightLeapingCharge, CardCatalog.KnightJoust, CardCatalog.KnightWindmill,
                CardCatalog.BishopDiagonalLight, CardCatalog.BishopCandleVigil,
                CardCatalog.RookArrowSlits, CardCatalog.RookBatteringRam, CardCatalog.RookTrebuchet, CardCatalog.RookFireVolley,
                CardCatalog.QueenMirrorFlash,
                CardCatalog.KingEclipse, CardCatalog.KingGrandArmy, CardCatalog.KingFireworks,
                CardCatalog.CommonLogs, CardCatalog.CommonWhirlwind,
                // 移動補助カード (#109)
                CardCatalog.PawnWarDrum, CardCatalog.PawnZigzagMarch,
                CardCatalog.KnightMountainPass, CardCatalog.KnightRetreat, CardCatalog.KnightFeint,
                CardCatalog.BishopCloisterTurn, CardCatalog.BishopPrayerStep,
                CardCatalog.RookIronRuts, CardCatalog.RookSiegeTower,
                CardCatalog.QueenMasks,
                CardCatalog.KingSecretPassage,
                CardCatalog.CommonHiddenPath, CardCatalog.CommonFerry,
                // しばらく続く効果のカードと、相手の手札を捨てさせるカード (#110)
                CardCatalog.RookBallista, CardCatalog.KnightGauntlet, CardCatalog.KnightSmithy, CardCatalog.BishopBellTower,
                CardCatalog.KingTreasury, CardCatalog.QueenFogVeil, CardCatalog.QueenLeadShackle, CardCatalog.BishopCenser,
                CardCatalog.QueenRavenLetter,
                // 試合の中の数でダメージが決まる攻撃カード (#120)
                CardCatalog.PawnMarchTally, CardCatalog.BishopLitany, CardCatalog.QueenChainLash, CardCatalog.QueenFogBlade,
                CardCatalog.QueenSpentGold, CardCatalog.QueenTollOfSteps,
                // 罠のカードと女王の扇 (#134)
                CardCatalog.CommonSnare, CardCatalog.KnightPitfall, CardCatalog.QueenPoisonRose, CardCatalog.CommonCaltrops,
                CardCatalog.CommonLantern, CardCatalog.QueenFan,
                // 攻撃・回復などの採用カード (#137)
                CardCatalog.CommonFourWinds, CardCatalog.CommonFallingStar, CardCatalog.CommonMorningFog,
                CardCatalog.CommonFieldKitchen, CardCatalog.CommonHerbDrying,
                // ドロー・手札・コストに関わるカード (#136)
                CardCatalog.CommonBottles, CardCatalog.CommonSignalFire, CardCatalog.PawnSpearWall, CardCatalog.CommonBorrowedTime,
                CardCatalog.KingTollGate, CardCatalog.CommonOldMap, CardCatalog.CommonScavenger, CardCatalog.KingAllIn,
                // 女王の錠前 (#141)
                CardCatalog.QueenPadlock,
            }));
        }

        [Test]
        public void 同じIDは同じインスタンスを返す()
        {
            // docs/decisions/0018 の 3-A: 同じカードは同じインスタンスで表し、デッキの検査は参照で数える
            Assert.That(CardCatalog.Get(CardCatalog.RookBeacon), Is.SameAs(CardCatalog.Get(CardCatalog.RookBeacon)));
        }

        [Test]
        public void 知らないIDは引けない()
        {
            Assert.That(CardCatalog.TryGet("no-such-card", out var card), Is.False);
            Assert.That(card, Is.Null);
            Assert.Throws<KeyNotFoundException>(() => CardCatalog.Get("no-such-card"));
        }

        [Test]
        public void IDがnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => CardCatalog.TryGet(null, out _));
            Assert.Throws<ArgumentNullException>(() => CardCatalog.Get(null));
        }

        // ---- 村の井戸 ----

        [Test]
        public void 村の井戸_使った駒の体力を2回復する()
        {
            var well = CardCatalog.Get(CardCatalog.CommonVillageWell);
            var match = MakeStarted(Fillers(10).Append(well), Fillers(10));
            _piece1.Health.Damage(5);

            Assert.That(match.TryUseCard(PlayerSide.Player1, well), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece1.Health.Current, Is.EqualTo(17));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(9));
        }

        [Test]
        public void 村の井戸_回復は上限20で止まり_満タンでも使える()
        {
            var well = CardCatalog.Get(CardCatalog.CommonVillageWell);
            var match = MakeStarted(Fillers(10).Append(well).Append(well), Fillers(10));
            _piece1.Health.Damage(1);

            match.TryUseCard(PlayerSide.Player1, well);
            Assert.That(_piece1.Health.Current, Is.EqualTo(20));

            Assert.That(match.TryUseCard(PlayerSide.Player1, well), Is.EqualTo(MatchActionResult.Success));
            Assert.That(_piece1.Health.Current, Is.EqualTo(20));
        }

        // ---- 王の祝宴 ----

        [Test]
        public void 王の祝宴_手札が上限の5枚になるまで引く()
        {
            var pavilion = CardCatalog.Get(CardCatalog.KingPavilion);
            var match = MakeStarted(Fillers(10).Append(pavilion), Fillers(10));
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, pavilion), Is.EqualTo(MatchActionResult.Success));

            // 3 枚から使って 2 枚になり、3 枚引いて 5 枚 ドローのコストは払わない
            Assert.That(player.Hand.Count, Is.EqualTo(Config.HandLimit));
            Assert.That(player.DeckCount, Is.EqualTo(10 + 1 - 3 - 3));
            Assert.That(player.RemainingCost, Is.EqualTo(10 - 6));
            Assert.That(player.NextDrawCost, Is.EqualTo(Config.FirstDrawCost));
        }

        [Test]
        public void 王の祝宴の部品_手札が上限のときは引かない()
        {
            // カードを使うと手札が 1 枚減るので、上限のまま部品が動く場面は、同じ部品を 2 つ並べて作る
            var fillTwice = new SpecialCard("仮", 0, DeckType.Common, new CardEffect[] { new FillHandEffect(), new FillHandEffect() });
            var match = MakeStarted(Fillers(10).Append(fillTwice), Fillers(10));
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, fillTwice);

            Assert.That(player.Hand.Count, Is.EqualTo(Config.HandLimit));
            Assert.That(player.DeckCount, Is.EqualTo(10 + 1 - 3 - 3));
        }

        [Test]
        public void 王の祝宴_山札が空なら捨て札を切り直して引く()
        {
            var pavilion = CardCatalog.Get(CardCatalog.KingPavilion);
            // 1P の山札は 4 枚 3 枚配ると残りは 1 枚
            var match = MakeStarted(new[] { Filler, Filler, Filler, pavilion }, Fillers(10));
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, pavilion);

            // 山札の 1 枚を引き、捨て札 (使った祝宴) を切り直して引くと、引けるカードがなくなって止まる
            Assert.That(player.Hand.Count, Is.EqualTo(4));
            Assert.That(player.DeckCount, Is.EqualTo(0));
            Assert.That(player.DiscardCount, Is.EqualTo(0));
        }

        // ---- 狼煙台 ----

        [Test]
        public void 狼煙台_この手番のコストが2増え_自分の駒に2ダメージ()
        {
            var beacon = CardCatalog.Get(CardCatalog.RookBeacon);
            var match = MakeStarted(Fillers(10).Append(beacon), Fillers(10), cost: 3);

            Assert.That(match.TryUseCard(PlayerSide.Player1, beacon), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(5));
            Assert.That(_piece1.Health.Current, Is.EqualTo(18));
            Assert.That(_piece2.Health.Current, Is.EqualTo(20));
        }

        [Test]
        public void 狼煙台_同じ手番の2枚目は使えず_手札も捨て札もコストも体力も変わらない()
        {
            var beacon = CardCatalog.Get(CardCatalog.RookBeacon);
            var match = MakeStarted(Fillers(10).Append(beacon).Append(beacon), Fillers(10), cost: 3);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, beacon);
            var before = Snapshot(player);

            var result = match.TryUseCard(PlayerSide.Player1, beacon);

            Assert.That(result, Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(Snapshot(player), Is.EqualTo(before));
            Assert.That(_piece1.Health.Current, Is.EqualTo(18));
        }

        [Test]
        public void 狼煙台_次の自分の手番にはまた使える()
        {
            var beacon = CardCatalog.Get(CardCatalog.RookBeacon);
            var match = MakeStarted(Fillers(10).Append(beacon).Append(beacon), Fillers(10), cost: 3);
            match.TryUseCard(PlayerSide.Player1, beacon);
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, beacon), Is.EqualTo(MatchActionResult.Success));
            Assert.That(_piece1.Health.Current, Is.EqualTo(16));
        }

        // ---- 公平の天秤 ----

        [Test]
        public void 公平の天秤_手札が相手より少なければ同じ枚数まで引く()
        {
            var scale = CardCatalog.Get(CardCatalog.CommonBalanceScale);
            var match = MakeStarted(Fillers(10).Append(scale), Fillers(10));
            var player = match.GetPlayer(PlayerSide.Player1);
            // 1P は 3 枚から 1 枚引いて 4 枚にする
            match.TryDraw(PlayerSide.Player1);

            // 天秤を使うと 3 枚になり、相手は 4 枚なので 1 枚引いて同じ枚数にする
            Assert.That(match.TryUseCard(PlayerSide.Player1, scale), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.Hand.Count, Is.EqualTo(4));
            Assert.That(player.DeckCount, Is.EqualTo(10 + 1 - 3 - 1 - 1));
            Assert.That(player.RemainingCost, Is.EqualTo(10 - Config.FirstDrawCost - 2));
            Assert.That(player.NextDrawCost, Is.EqualTo(Config.ExtraDrawCost));
        }

        [Test]
        public void 公平の天秤_引くのは最大2枚()
        {
            var scale = CardCatalog.Get(CardCatalog.CommonBalanceScale);
            var match = MakeStarted(Fillers(10).Append(scale), Fillers(10));
            var player = match.GetPlayer(PlayerSide.Player1);
            // 1P は 3 枚から 2 枚を使って 1 枚 (天秤だけ) にする (コスト 0 の札)
            match.TryUseCard(PlayerSide.Player1, Filler);
            match.TryUseCard(PlayerSide.Player1, Filler);

            // 天秤を使うと 0 枚になり、相手は 4 枚で差は 4 だが、引くのは 2 枚まで
            Assert.That(match.TryUseCard(PlayerSide.Player1, scale), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.Hand.Count, Is.EqualTo(2));
            Assert.That(player.RemainingCost, Is.EqualTo(10 - 2));
        }

        [Test]
        public void 公平の天秤_手札が相手以上なら引かないが使える()
        {
            var scale = CardCatalog.Get(CardCatalog.CommonBalanceScale);
            // 2P (後攻) は 4 枚、1P は 3 枚 2P が天秤を使うと 3 枚で相手と同じなので引かない
            var match = MakeStarted(Fillers(10), Fillers(10).Append(scale));
            match.EndTurn(PlayerSide.Player1);
            var player = match.GetPlayer(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player2, scale), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.Hand.Count, Is.EqualTo(3));
            Assert.That(player.DeckCount, Is.EqualTo(10 + 1 - 4));
            Assert.That(player.DiscardCount, Is.EqualTo(1));
        }
    }
}
