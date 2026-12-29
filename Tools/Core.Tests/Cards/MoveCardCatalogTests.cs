using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Timings;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// カタログに入れた移動補助カード (仕様書「カード一覧」) の値・行き先の候補・効果のテスト (#109)
    /// 候補のマスの出し方と、使うときの失敗の扱いは MoveCardTests で確かめ、ここではカードごとに仕様どおりの候補と効果を持つことを確かめる
    /// </summary>
    public class MoveCardCatalogTests
    {
        /// <summary>8×8 の標準の設定</summary>
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>1P の駒</summary>
        private Piece _piece1;

        /// <summary>2P の駒</summary>
        private Piece _piece2;

        /// <summary>移動のタイミングを記録する処理</summary>
        private sealed class MoveLogRule : TimingRule
        {
            /// <summary>呼ばれた順の記録</summary>
            public readonly List<string> Log = new List<string>();

            /// <summary>移動開始時を記録する</summary>
            public override void OnMoveStart(MoveStartArgs args) => Log.Add("MoveStart");

            /// <summary>移動中を記録する</summary>
            public override void OnMoving(MovingArgs args) => Log.Add("Moving");

            /// <summary>移動終了時を記録する</summary>
            public override void OnMoveEnd(MoveEndArgs args) => Log.Add("MoveEnd");
        }

        /// <summary>
        /// 1P (キング) を p1、2P (キング) を p2 に置き、first が先攻の試合を始める
        /// 山札はシャッフルせず末尾から配るので、両者の手札の末尾に cards が入る コストは毎手番 10
        /// </summary>
        private Match<Card> MakeStarted((int X, int Y) p1, (int X, int Y) p2, PlayerSide first, params Card[] cards)
        {
            return MakeStarted(p1, p2, first, cards, new TimingRule[0]);
        }

        /// <summary>タイミングの処理を足して試合を始める ほかは上と同じ</summary>
        private Match<Card> MakeStarted((int X, int Y) p1, (int X, int Y) p2, PlayerSide first, Card[] cards, TimingRule[] rules)
        {
            var board = new GameBoard(Config);
            _piece1 = new Piece(PieceKind.King, PlayerSide.Player1, Config);
            _piece2 = new Piece(PieceKind.King, PlayerSide.Player2, Config);
            board.Place(_piece1, new BoardPosition(p1.X, p1.Y));
            board.Place(_piece2, new BoardPosition(p2.X, p2.Y));
            var match = new Match<Card>(Config, board, _piece1, _piece2,
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10).Concat(cards), new CardEffectTests.NoShuffleRandom()),
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10).Concat(cards), new CardEffectTests.NoShuffleRandom()),
                new FixedCostSupply(10), first, rules);
            match.Start();
            return match;
        }

        /// <summary>手番の人がカードで行ける候補のマス</summary>
        private static List<BoardPosition> Destinations(Match<Card> match, Card card)
        {
            var results = new List<BoardPosition>();
            match.GetCardDestinations(card, results);
            return results;
        }

        /// <summary>座標の組からマスの一覧を作る</summary>
        private static BoardPosition[] Squares(params (int X, int Y)[] squares)
        {
            return squares.Select(s => new BoardPosition(s.X, s.Y)).ToArray();
        }

        /// <summary>駒の今のマス</summary>
        private static BoardPosition PositionOf(Match<Card> match, Piece piece)
        {
            match.Board.TryGetPosition(piece, out var position);
            return position;
        }

        // ---- 値 ----

        [TestCase(CardCatalog.KnightMountainPass, "峠越え", 1, DeckType.Knight)]
        [TestCase(CardCatalog.KnightRetreat, "退き駆け", 2, DeckType.Knight)]
        [TestCase(CardCatalog.KnightFeint, "陽動の蹄", 2, DeckType.Knight)]
        [TestCase(CardCatalog.RookIronRuts, "鉄の轍", 1, DeckType.Rook)]
        [TestCase(CardCatalog.RookSiegeTower, "攻城塔", 3, DeckType.Rook)]
        [TestCase(CardCatalog.CommonFerry, "渡し舟", 1, DeckType.Common)]
        [TestCase(CardCatalog.KingSecretPassage, "王の抜け道", 5, DeckType.King)]
        [TestCase(CardCatalog.BishopCloisterTurn, "回廊の曲がり角", 1, DeckType.Bishop)]
        [TestCase(CardCatalog.BishopPrayerStep, "祈りの一歩", 2, DeckType.Bishop)]
        [TestCase(CardCatalog.CommonHiddenPath, "斜めの抜け道", 1, DeckType.Common)]
        [TestCase(CardCatalog.PawnWarDrum, "行軍の太鼓", 2, DeckType.Pawn)]
        [TestCase(CardCatalog.PawnZigzagMarch, "千鳥足の行軍", 3, DeckType.Pawn)]
        public void 移動補助カードは仕様書の名前とコストとデッキタイプを持ち_行き先を選ぶ(string id, string name, int cost, DeckType deckType)
        {
            var card = CardCatalog.Get(id);

            Assert.That(card, Is.InstanceOf<MoveSupportCard>());
            Assert.That(card.Name, Is.EqualTo(name));
            Assert.That(card.Kind, Is.EqualTo(CardKind.MoveSupport));
            Assert.That(card.Cost, Is.EqualTo(cost));
            Assert.That(card.DeckType, Is.EqualTo(deckType));
            Assert.That(card.UsesDestination, Is.True);
            Assert.That(CardCatalog.Get(id), Is.SameAs(card));
        }

        // ---- 峠越え ----

        [Test]
        public void 峠越えの候補はL字の8マスで_敵の駒がいるマスは選べない()
        {
            var card = CardCatalog.Get(CardCatalog.KnightMountainPass);
            var match = MakeStarted((3, 3), (4, 5), PlayerSide.Player1, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((2, 5), (5, 4), (1, 4), (5, 2), (1, 2), (4, 1), (2, 1))));
        }

        [Test]
        public void 峠越えは間の駒を飛び越えて止まる()
        {
            var card = CardCatalog.Get(CardCatalog.KnightMountainPass);
            // 敵の駒が (3, 4) にいても、(4, 5) へ跳べる
            var match = MakeStarted((3, 3), (3, 4), PlayerSide.Player1, card);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(4, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, _piece1), Is.EqualTo(new BoardPosition(4, 5)));
        }

        // ---- 退き駆け ----

        [Test]
        public void 退き駆けの候補はL字のうち後ろの4マス_1P()
        {
            var card = CardCatalog.Get(CardCatalog.KnightRetreat);
            var match = MakeStarted((3, 3), (7, 7), PlayerSide.Player1, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((2, 1), (4, 1), (1, 2), (5, 2))));
        }

        [Test]
        public void 退き駆けの候補はL字のうち後ろの4マス_2Pは盤の上向きが後ろ()
        {
            var card = CardCatalog.Get(CardCatalog.KnightRetreat);
            var match = MakeStarted((0, 0), (3, 4), PlayerSide.Player2, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((2, 6), (4, 6), (1, 5), (5, 5))));
        }

        [Test]
        public void 退き駆けは止まるマスが空いていなければ選べず_移動したら1枚引く()
        {
            var card = CardCatalog.Get(CardCatalog.KnightRetreat);
            var match = MakeStarted((3, 3), (2, 1), PlayerSide.Player1, card);
            var player = match.GetPlayer(PlayerSide.Player1);
            var hand = player.Hand.Count;

            Assert.That(Destinations(match, card), Does.Not.Contain(new BoardPosition(2, 1)));
            Assert.That(match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(4, 1)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, _piece1), Is.EqualTo(new BoardPosition(4, 1)));
            // 使った 1 枚が減り、効果で 1 枚引く
            Assert.That(player.Hand.Count, Is.EqualTo(hand));
        }

        // ---- 陽動の蹄 ----

        [Test]
        public void 陽動の蹄の候補はL字の止まるマスが空いているもの()
        {
            var card = CardCatalog.Get(CardCatalog.KnightFeint);
            var match = MakeStarted((3, 3), (4, 5), PlayerSide.Player1, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((2, 5), (5, 4), (1, 4), (5, 2), (1, 2), (4, 1), (2, 1))));
        }

        [Test]
        public void 陽動の蹄は移動する前にいたマスのまわり8マスの相手の駒に2ダメージ()
        {
            var card = CardCatalog.Get(CardCatalog.KnightFeint);
            var match = MakeStarted((3, 3), (4, 4), PlayerSide.Player1, card);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(1, 2)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, _piece1), Is.EqualTo(new BoardPosition(1, 2)));
            Assert.That(_piece2.Health.Current, Is.EqualTo(Config.MaxHealth - 2));
            Assert.That(_piece1.Health.Current, Is.EqualTo(Config.MaxHealth));
        }

        [Test]
        public void 陽動の蹄は移動した先のまわりにいる相手の駒には当たらない()
        {
            var card = CardCatalog.Get(CardCatalog.KnightFeint);
            // (0, 2) は行き先 (1, 2) の隣だが、元のマス (3, 3) のまわり 8 マスではない
            var match = MakeStarted((3, 3), (0, 2), PlayerSide.Player1, card);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(1, 2)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece2.Health.Current, Is.EqualTo(Config.MaxHealth));
        }

        // ---- 鉄の轍 ----

        [Test]
        public void 鉄の轍の候補は上下左右に3マスまでで_途中に駒があればその手前まで()
        {
            var card = CardCatalog.Get(CardCatalog.RookIronRuts);
            var match = MakeStarted((3, 3), (3, 5), PlayerSide.Player1, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares(
                (3, 4),
                (3, 2), (3, 1), (3, 0),
                (4, 3), (5, 3), (6, 3),
                (2, 3), (1, 3), (0, 3))));
        }

        // ---- 攻城塔 ----

        [Test]
        public void 攻城塔の候補は上下左右に2マスまでで_途中に駒があればその手前まで()
        {
            var card = CardCatalog.Get(CardCatalog.RookSiegeTower);
            var match = MakeStarted((3, 3), (4, 3), PlayerSide.Player1, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((3, 4), (3, 5), (3, 2), (3, 1), (2, 3), (1, 3))));
        }

        [Test]
        public void 攻城塔は進んだ先の上下左右の隣にいる相手の駒にダメージ3()
        {
            var card = CardCatalog.Get(CardCatalog.RookSiegeTower);
            var match = MakeStarted((3, 3), (4, 5), PlayerSide.Player1, card);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(3, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece2.Health.Current, Is.EqualTo(Config.MaxHealth - 3));
        }

        [Test]
        public void 攻城塔は進んだ先の斜め隣の相手の駒には当たらない()
        {
            var card = CardCatalog.Get(CardCatalog.RookSiegeTower);
            var match = MakeStarted((3, 3), (4, 6), PlayerSide.Player1, card);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(3, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece2.Health.Current, Is.EqualTo(Config.MaxHealth));
        }

        // ---- 渡し舟 ----

        [Test]
        public void 渡し舟の候補は上下左右の2マス先で_間の駒は飛び越える()
        {
            var card = CardCatalog.Get(CardCatalog.CommonFerry);
            var match = MakeStarted((3, 3), (3, 4), PlayerSide.Player1, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((3, 5), (3, 1), (5, 3), (1, 3))));
        }

        [Test]
        public void 渡し舟は止まるマスに駒がいれば選べない()
        {
            var card = CardCatalog.Get(CardCatalog.CommonFerry);
            var match = MakeStarted((3, 3), (3, 5), PlayerSide.Player1, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((3, 1), (5, 3), (1, 3))));
        }

        // ---- 王の抜け道 ----

        [Test]
        public void 王の抜け道の候補は盤の空いているマスすべて()
        {
            var card = CardCatalog.Get(CardCatalog.KingSecretPassage);
            var match = MakeStarted((3, 3), (4, 5), PlayerSide.Player1, card);

            var destinations = Destinations(match, card);

            Assert.That(destinations, Has.Count.EqualTo(Config.BoardWidth * Config.BoardHeight - 2));
            Assert.That(destinations, Does.Not.Contain(new BoardPosition(3, 3)));
            Assert.That(destinations, Does.Not.Contain(new BoardPosition(4, 5)));
            Assert.That(destinations, Is.Unique);
        }

        [Test]
        public void 王の抜け道は1回の手番に1枚だけ使える()
        {
            var card = CardCatalog.Get(CardCatalog.KingSecretPassage);
            var match = MakeStarted((3, 3), (4, 5), PlayerSide.Player1, card, card);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(7, 0)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(0, 0)), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(PositionOf(match, _piece1), Is.EqualTo(new BoardPosition(7, 0)));
        }

        // ---- 回廊の曲がり角・祈りの一歩 ----

        [TestCase(CardCatalog.BishopCloisterTurn)]
        [TestCase(CardCatalog.BishopPrayerStep)]
        public void 回廊の曲がり角と祈りの一歩の候補は上下左右の1マスで_行き先が空いていること(string id)
        {
            var card = CardCatalog.Get(id);
            var match = MakeStarted((3, 3), (3, 4), PlayerSide.Player1, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((3, 2), (4, 3), (2, 3))));
        }

        [Test]
        public void 回廊の曲がり角は引かない()
        {
            var card = CardCatalog.Get(CardCatalog.BishopCloisterTurn);
            var match = MakeStarted((3, 3), (7, 7), PlayerSide.Player1, card);
            var player = match.GetPlayer(PlayerSide.Player1);
            var hand = player.Hand.Count;

            Assert.That(match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(4, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.Hand.Count, Is.EqualTo(hand - 1));
        }

        [Test]
        public void 祈りの一歩は移動したあと1枚引く()
        {
            var card = CardCatalog.Get(CardCatalog.BishopPrayerStep);
            var match = MakeStarted((3, 3), (7, 7), PlayerSide.Player1, card);
            var player = match.GetPlayer(PlayerSide.Player1);
            var hand = player.Hand.Count;

            Assert.That(match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(4, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, _piece1), Is.EqualTo(new BoardPosition(4, 3)));
            Assert.That(player.Hand.Count, Is.EqualTo(hand));
        }

        // ---- 斜めの抜け道 ----

        [Test]
        public void 斜めの抜け道の候補は斜めの1マス()
        {
            var card = CardCatalog.Get(CardCatalog.CommonHiddenPath);
            var match = MakeStarted((3, 3), (4, 4), PlayerSide.Player1, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((2, 4), (4, 2), (2, 2))));
        }

        // ---- 行軍の太鼓 ----

        [Test]
        public void 行軍の太鼓の候補は斜め前の左右の1マス_1P()
        {
            var card = CardCatalog.Get(CardCatalog.PawnWarDrum);
            var match = MakeStarted((3, 3), (7, 7), PlayerSide.Player1, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((2, 4), (4, 4))));
        }

        [Test]
        public void 行軍の太鼓の候補は斜め前の左右の1マス_2Pは盤の下向きが前()
        {
            var card = CardCatalog.Get(CardCatalog.PawnWarDrum);
            var match = MakeStarted((0, 0), (3, 4), PlayerSide.Player2, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((2, 3), (4, 3))));
        }

        [Test]
        public void 行軍の太鼓は行き先が空いていなければ選べず_移動したあと1枚引く()
        {
            var card = CardCatalog.Get(CardCatalog.PawnWarDrum);
            var match = MakeStarted((3, 3), (4, 4), PlayerSide.Player1, card);
            var player = match.GetPlayer(PlayerSide.Player1);
            var hand = player.Hand.Count;

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((2, 4))));
            Assert.That(match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(2, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, _piece1), Is.EqualTo(new BoardPosition(2, 4)));
            Assert.That(player.Hand.Count, Is.EqualTo(hand));
        }
    

        // ---- 千鳥足の行軍 (2 回目の選び方は FollowUpMoveTests) ----

        [Test]
        public void 千鳥足の行軍の1回目の候補は斜め前の左右の1マス()
        {
            var card = CardCatalog.Get(CardCatalog.PawnZigzagMarch);
            var match = MakeStarted((3, 3), (4, 4), PlayerSide.Player1, card);

            Assert.That(Destinations(match, card), Is.EquivalentTo(Squares((2, 4))));
        }

        // ---- 入れ替えの仮面 ----

        [Test]
        public void 入れ替えの仮面は仕様書の名前とコストとデッキタイプを持ち_行き先を選ばずに使う()
        {
            // 対象は選ばせない (ユーザーの判断、docs/decisions/0028)
            var card = CardCatalog.Get(CardCatalog.QueenMasks);

            Assert.That(card, Is.InstanceOf<MoveSupportCard>());
            Assert.That(card.Name, Is.EqualTo("入れ替えの仮面"));
            Assert.That(card.Kind, Is.EqualTo(CardKind.MoveSupport));
            Assert.That(card.Cost, Is.EqualTo(4));
            Assert.That(card.DeckType, Is.EqualTo(DeckType.Queen));
            Assert.That(card.UsesDestination, Is.False);
            Assert.That(CardCatalog.Get(CardCatalog.QueenMasks), Is.SameAs(card));
        }

        [Test]
        public void 入れ替えの仮面は自分の駒と相手の駒の位置を入れ替える()
        {
            var card = CardCatalog.Get(CardCatalog.QueenMasks);
            var match = MakeStarted((3, 3), (5, 6), PlayerSide.Player1, card);
            var player = match.GetPlayer(PlayerSide.Player1);
            var cost = player.RemainingCost;

            Assert.That(Destinations(match, card), Is.Empty);
            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, _piece1), Is.EqualTo(new BoardPosition(5, 6)));
            Assert.That(PositionOf(match, _piece2), Is.EqualTo(new BoardPosition(3, 3)));
            Assert.That(player.RemainingCost, Is.EqualTo(cost - card.Cost));
        }

        [Test]
        public void 入れ替えの仮面は行き先を付けると使えない()
        {
            var card = CardCatalog.Get(CardCatalog.QueenMasks);
            var match = MakeStarted((3, 3), (5, 6), PlayerSide.Player1, card);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(5, 6)), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(PositionOf(match, _piece1), Is.EqualTo(new BoardPosition(3, 3)));
        }

        [Test]
        public void 入れ替えは移動として扱わず_移動のタイミングもこの手番の移動の回数も変えない()
        {
            // 位置を入れ替えるだけ (ユーザーの判断、docs/decisions/0028)
            var card = CardCatalog.Get(CardCatalog.QueenMasks);
            var rule = new MoveLogRule();
            var match = MakeStarted((3, 3), (5, 6), PlayerSide.Player1, new[] { card }, new TimingRule[] { rule });

            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));

            Assert.That(rule.Log, Is.Empty);
            Assert.That(match.GetPlayer(PlayerSide.Player1).MovesThisTurn, Is.EqualTo(0));
            Assert.That(match.GetPlayer(PlayerSide.Player2).MovesThisTurn, Is.EqualTo(0));
        }

        [Test]
        public void 入れ替えの仮面は1回の手番に1枚だけ使える()
        {
            var card = CardCatalog.Get(CardCatalog.QueenMasks);
            var match = MakeStarted((3, 3), (5, 6), PlayerSide.Player1, card, card);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(PositionOf(match, _piece1), Is.EqualTo(new BoardPosition(5, 6)));
        }
    }
}
