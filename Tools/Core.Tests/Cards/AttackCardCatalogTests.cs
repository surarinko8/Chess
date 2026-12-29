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
    /// カタログに入れた攻撃カード 16 枚 (仕様書「カード一覧」) の値・範囲・ダメージのテスト (#108)
    /// 範囲の形そのものは AttackRangeShapeTests で確かめ、ここではカードが仕様どおりの形と値を持つことを確かめる
    /// </summary>
    public class AttackCardCatalogTests
    {
        /// <summary>8×8 の標準の設定</summary>
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>体力の最大 (20)</summary>
        private static readonly int Max = Config.MaxHealth;

        /// <summary>1P の駒</summary>
        private Piece _piece1;

        /// <summary>2P の駒</summary>
        private Piece _piece2;

        /// <summary>ダメージを与えるとき・受けるときに、受けた駒を記録する処理</summary>
        private sealed class DamageLogRule : TimingRule
        {
            /// <summary>"Deal" / "Take" と受けた駒の持ち主の記録</summary>
            public readonly List<string> Log = new List<string>();

            /// <summary>与えるときを記録する</summary>
            public override void OnDealDamage(DamageArgs args) => Log.Add("Deal " + args.TargetPiece.Owner);

            /// <summary>受けるときを記録する</summary>
            public override void OnTakeDamage(DamageArgs args) => Log.Add("Take " + args.TargetPiece.Owner);
        }

        /// <summary>
        /// 1P (キング) を p1、2P (キング) を p2 に置き、1P が先攻の試合を始める
        /// 山札はシャッフルせず末尾から配るので、両者の手札の末尾に card が入る コストは毎手番 10
        /// </summary>
        private Match<Card> MakeStarted(Card card, (int X, int Y) p1, (int X, int Y) p2, params TimingRule[] rules)
        {
            var board = new GameBoard(Config);
            _piece1 = new Piece(PieceKind.King, PlayerSide.Player1, Config);
            _piece2 = new Piece(PieceKind.King, PlayerSide.Player2, Config);
            board.Place(_piece1, new BoardPosition(p1.X, p1.Y));
            board.Place(_piece2, new BoardPosition(p2.X, p2.Y));
            var match = new Match<Card>(Config, board, _piece1, _piece2,
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10).Append(card), new CardEffectTests.NoShuffleRandom()),
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10).Append(card), new CardEffectTests.NoShuffleRandom()),
                new FixedCostSupply(10), PlayerSide.Player1, rules);
            match.Start();
            return match;
        }

        /// <summary>カタログの攻撃カードを引く</summary>
        private static AttackCard Attack(string id) => (AttackCard)CardCatalog.Get(id);

        /// <summary>範囲のマスを求める</summary>
        private static List<BoardPosition> Positions(AttackRange range, CardContext context)
        {
            var results = new List<BoardPosition>();
            range.GetPositions(context, results);
            return results;
        }

        /// <summary>範囲の形の名前から、比べる元になる範囲を作る (形は AttackRangeShapeTests で確かめている)</summary>
        private static AttackRange Shape(string name)
        {
            switch (name)
            {
                case "KnightForward": return RangeShapes.KnightForward();
                case "KnightMoves": return RangeShapes.KnightMoves();
                case "ForwardSquare2": return RangeShapes.ForwardSquare(2);
                case "Pinwheel": return RangeShapes.Pinwheel();
                case "DiagonalLines": return RangeShapes.DiagonalLines();
                case "DiagonalNeighbors": return RangeShapes.DiagonalNeighbors();
                case "Sideways2": return RangeShapes.Sideways(2);
                case "ForwardLine": return RangeShapes.ForwardLine();
                case "CenterColumns": return RangeShapes.CenterColumns();
                case "OrthogonalLines": return RangeShapes.OrthogonalLines();
                case "EightDirections2": return RangeShapes.EightDirections(2);
                case "SquareAround2": return RangeShapes.SquareAround(2);
                case "FarHalf": return RangeShapes.FarHalf();
                case "WholeBoard": return RangeShapes.WholeBoard();
                case "ForwardRow2": return RangeShapes.ForwardRow(2);
                case "Ring2": return RangeShapes.Ring(2);
                default: throw new KeyNotFoundException(name);
            }
        }

        // ---- 値と範囲 ----

        [TestCase(CardCatalog.KnightForkRoad, "分かれ道の蹄", 2, DeckType.Knight, false)]
        [TestCase(CardCatalog.KnightLeapingCharge, "跳躍の突撃", 3, DeckType.Knight, false)]
        [TestCase(CardCatalog.KnightJoust, "一騎討ちの槍", 3, DeckType.Knight, false)]
        [TestCase(CardCatalog.KnightWindmill, "風車への突撃", 4, DeckType.Knight, false)]
        [TestCase(CardCatalog.BishopDiagonalLight, "斜光の裁き", 3, DeckType.Bishop, false)]
        [TestCase(CardCatalog.BishopCandleVigil, "祈りの灯火", 3, DeckType.Bishop, false)]
        [TestCase(CardCatalog.RookArrowSlits, "矢狭間の斉射", 1, DeckType.Rook, false)]
        [TestCase(CardCatalog.RookBatteringRam, "破城槌", 2, DeckType.Rook, false)]
        [TestCase(CardCatalog.RookTrebuchet, "投石機", 3, DeckType.Rook, true)]
        [TestCase(CardCatalog.RookFireVolley, "火矢の雨", 4, DeckType.Rook, false)]
        [TestCase(CardCatalog.QueenMirrorFlash, "鏡の閃光", 4, DeckType.Queen, false)]
        [TestCase(CardCatalog.KingEclipse, "黄金の日蝕", 5, DeckType.King, false)]
        [TestCase(CardCatalog.KingGrandArmy, "大軍の号令", 7, DeckType.King, true)]
        [TestCase(CardCatalog.KingFireworks, "祝祭の花火", 7, DeckType.King, true)]
        [TestCase(CardCatalog.CommonLogs, "転がる丸太", 2, DeckType.Common, false)]
        [TestCase(CardCatalog.CommonWhirlwind, "つむじ風", 2, DeckType.Common, false)]
        public void 攻撃カードは仕様書の名前とコストとデッキタイプを持ち_自分に当たるかが決まっている(
            string id, string name, int cost, DeckType deckType, bool friendlyFire)
        {
            var card = Attack(id);

            Assert.That(card.Name, Is.EqualTo(name));
            Assert.That(card.Kind, Is.EqualTo(CardKind.Attack));
            Assert.That(card.Cost, Is.EqualTo(cost));
            Assert.That(card.DeckType, Is.EqualTo(deckType));
            Assert.That(card.FriendlyFire, Is.EqualTo(friendlyFire));
            Assert.That(CardCatalog.Get(id), Is.SameAs(card));
        }

        [TestCase(CardCatalog.KnightForkRoad, "KnightForward")]
        [TestCase(CardCatalog.KnightLeapingCharge, "KnightMoves")]
        [TestCase(CardCatalog.KnightJoust, "ForwardSquare2")]
        [TestCase(CardCatalog.KnightWindmill, "Pinwheel")]
        [TestCase(CardCatalog.BishopDiagonalLight, "DiagonalLines")]
        [TestCase(CardCatalog.BishopCandleVigil, "DiagonalNeighbors")]
        [TestCase(CardCatalog.RookArrowSlits, "Sideways2")]
        [TestCase(CardCatalog.RookBatteringRam, "ForwardLine")]
        [TestCase(CardCatalog.RookTrebuchet, "CenterColumns")]
        [TestCase(CardCatalog.RookFireVolley, "OrthogonalLines")]
        [TestCase(CardCatalog.QueenMirrorFlash, "EightDirections2")]
        [TestCase(CardCatalog.KingEclipse, "SquareAround2")]
        [TestCase(CardCatalog.KingGrandArmy, "FarHalf")]
        [TestCase(CardCatalog.KingFireworks, "WholeBoard")]
        [TestCase(CardCatalog.CommonLogs, "ForwardRow2")]
        [TestCase(CardCatalog.CommonWhirlwind, "Ring2")]
        public void 攻撃カードの範囲は仕様書の形で_1Pと2Pの両方で同じ形になる(string id, string shape)
        {
            var card = Attack(id);
            var expected = Shape(shape);
            var board = new GameBoard(Config);
            var p1 = new Piece(PieceKind.King, PlayerSide.Player1, Config);
            var p2 = new Piece(PieceKind.King, PlayerSide.Player2, Config);
            board.Place(p1, new BoardPosition(3, 3));
            board.Place(p2, new BoardPosition(4, 4));

            foreach (var user in new[] { p1, p2 })
            {
                var context = new CardContext(user, board);
                Assert.That(Positions(card.Range, context), Is.EquivalentTo(Positions(expected, context)), user.Owner.ToString());
            }
        }

        // ---- ダメージ ----

        [TestCase(CardCatalog.KnightForkRoad, 3, 3, 4, 5, 16)]
        [TestCase(CardCatalog.KnightLeapingCharge, 3, 3, 1, 2, 17)]
        [TestCase(CardCatalog.KnightJoust, 3, 3, 3, 5, 15)]
        [TestCase(CardCatalog.KnightWindmill, 3, 3, 2, 5, 18)]
        [TestCase(CardCatalog.BishopDiagonalLight, 0, 0, 7, 7, 18)]
        [TestCase(CardCatalog.BishopCandleVigil, 3, 3, 4, 4, 18)]
        [TestCase(CardCatalog.RookArrowSlits, 3, 3, 1, 3, 18)]
        [TestCase(CardCatalog.RookBatteringRam, 3, 0, 3, 7, 17)]
        [TestCase(CardCatalog.RookTrebuchet, 0, 0, 4, 6, 17)]
        [TestCase(CardCatalog.RookFireVolley, 3, 3, 7, 3, 16)]
        [TestCase(CardCatalog.QueenMirrorFlash, 3, 3, 5, 5, 18)]
        [TestCase(CardCatalog.KingEclipse, 3, 3, 1, 5, 15)]
        [TestCase(CardCatalog.KingGrandArmy, 3, 0, 0, 4, 16)]
        [TestCase(CardCatalog.KingFireworks, 3, 0, 7, 7, 15)]
        [TestCase(CardCatalog.CommonLogs, 3, 3, 7, 5, 18)]
        [TestCase(CardCatalog.CommonWhirlwind, 3, 3, 5, 1, 18)]
        public void 範囲に入った敵の駒に仕様書のダメージを与える(string id, int x1, int y1, int x2, int y2, int enemyHealth)
        {
            var card = CardCatalog.Get(id);
            var match = MakeStarted(card, (x1, y1), (x2, y2));

            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece2.Health.Current, Is.EqualTo(enemyHealth));
        }

        [TestCase(CardCatalog.KnightForkRoad, 3, 3, 3, 5)]
        [TestCase(CardCatalog.KnightJoust, 3, 3, 3, 4)]
        [TestCase(CardCatalog.BishopCandleVigil, 3, 3, 3, 4)]
        [TestCase(CardCatalog.RookArrowSlits, 3, 3, 6, 3)]
        [TestCase(CardCatalog.RookBatteringRam, 3, 3, 3, 0)]
        [TestCase(CardCatalog.RookTrebuchet, 0, 0, 5, 7)]
        [TestCase(CardCatalog.KingGrandArmy, 3, 0, 3, 3)]
        [TestCase(CardCatalog.CommonLogs, 3, 3, 7, 6)]
        [TestCase(CardCatalog.CommonWhirlwind, 3, 3, 4, 4)]
        public void 範囲の外の敵の駒は無傷(string id, int x1, int y1, int x2, int y2)
        {
            var card = CardCatalog.Get(id);
            var match = MakeStarted(card, (x1, y1), (x2, y2));

            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece2.Health.Current, Is.EqualTo(Max));
        }

        [Test]
        public void 破城槌_2Pが使うと盤の下向きの縦一列に当たる()
        {
            var card = CardCatalog.Get(CardCatalog.RookBatteringRam);
            var match = MakeStarted(card, (3, 1), (3, 6));
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player2, card), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece1.Health.Current, Is.EqualTo(Max - 3));
        }

        // ---- 自分の駒に当たるか ----

        [TestCase(CardCatalog.KnightLeapingCharge)]
        [TestCase(CardCatalog.BishopDiagonalLight)]
        [TestCase(CardCatalog.RookFireVolley)]
        [TestCase(CardCatalog.QueenMirrorFlash)]
        [TestCase(CardCatalog.KingEclipse)]
        [TestCase(CardCatalog.CommonWhirlwind)]
        public void 自分の駒に当たらないカードは使った駒を減らさない(string id)
        {
            var card = CardCatalog.Get(id);
            var match = MakeStarted(card, (3, 3), (0, 7));

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_piece1.Health.Current, Is.EqualTo(Max));
        }

        [Test]
        public void 投石機_自分の駒が中央の縦2列にいれば自分にも当たる()
        {
            var card = CardCatalog.Get(CardCatalog.RookTrebuchet);
            var match = MakeStarted(card, (3, 0), (4, 7));

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_piece1.Health.Current, Is.EqualTo(Max - 3));
            Assert.That(_piece2.Health.Current, Is.EqualTo(Max - 3));
        }

        [Test]
        public void 投石機_自分の駒が中央の縦2列の外なら自分は無傷()
        {
            var card = CardCatalog.Get(CardCatalog.RookTrebuchet);
            var match = MakeStarted(card, (2, 0), (4, 7));

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_piece1.Health.Current, Is.EqualTo(Max));
        }

        [Test]
        public void 大軍の号令_自分の駒が奥の半分にいれば自分にも当たる()
        {
            var card = CardCatalog.Get(CardCatalog.KingGrandArmy);
            var match = MakeStarted(card, (2, 5), (0, 4));

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_piece1.Health.Current, Is.EqualTo(Max - 4));
            Assert.That(_piece2.Health.Current, Is.EqualTo(Max - 4));
        }

        [Test]
        public void 大軍の号令_自分の駒が手前の半分にいれば自分は無傷()
        {
            var card = CardCatalog.Get(CardCatalog.KingGrandArmy);
            var match = MakeStarted(card, (2, 3), (0, 4));

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_piece1.Health.Current, Is.EqualTo(Max));
        }

        [Test]
        public void 祝祭の花火_自分の駒にも当たり_与えるときと受けるときの両方を通る()
        {
            var card = CardCatalog.Get(CardCatalog.KingFireworks);
            var log = new DamageLogRule();
            var match = MakeStarted(card, (3, 0), (7, 7), log);

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_piece1.Health.Current, Is.EqualTo(Max - 5));
            Assert.That(_piece2.Health.Current, Is.EqualTo(Max - 5));
            Assert.That(log.Log, Is.EquivalentTo(new[] { "Deal Player1", "Take Player1", "Deal Player2", "Take Player2" }));
        }

        // ---- 条件つきの効果 ----

        [Test]
        public void 風車への突撃_この手番に自分の駒が移動していればダメージ4()
        {
            var card = CardCatalog.Get(CardCatalog.KnightWindmill);
            var match = MakeStarted(card, (3, 2), (2, 5));
            Assert.That(match.TryMove(PlayerSide.Player1, Direction.Up), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece2.Health.Current, Is.EqualTo(Max - 4));
        }

        [Test]
        public void 風車への突撃_移動したのが前の自分の手番ならダメージ2()
        {
            var card = CardCatalog.Get(CardCatalog.KnightWindmill);
            var match = MakeStarted(card, (3, 2), (2, 5));
            match.TryMove(PlayerSide.Player1, Direction.Up);
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece2.Health.Current, Is.EqualTo(Max - 2));
        }

        [Test]
        public void 祈りの灯火_敵の駒に当たったら自分の駒の体力を2回復する()
        {
            var card = CardCatalog.Get(CardCatalog.BishopCandleVigil);
            var match = MakeStarted(card, (3, 3), (4, 4));
            _piece1.Health.Damage(5);

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_piece2.Health.Current, Is.EqualTo(Max - 2));
            Assert.That(_piece1.Health.Current, Is.EqualTo(Max - 3));
        }

        [Test]
        public void 祈りの灯火_敵の駒に当たらなければ回復しない()
        {
            var card = CardCatalog.Get(CardCatalog.BishopCandleVigil);
            var match = MakeStarted(card, (3, 3), (3, 5));
            _piece1.Health.Damage(5);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece1.Health.Current, Is.EqualTo(Max - 5));
        }

        [Test]
        public void 祈りの灯火_回復は上限20で止まる()
        {
            var card = CardCatalog.Get(CardCatalog.BishopCandleVigil);
            var match = MakeStarted(card, (3, 3), (2, 2));
            _piece1.Health.Damage(1);

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_piece1.Health.Current, Is.EqualTo(Max));
            Assert.That(match.GetPlayer(PlayerSide.Player1).HealCount, Is.EqualTo(1));
        }

        [Test]
        public void 祈りの灯火_敵がいなくても使えコストを払う()
        {
            var card = CardCatalog.Get(CardCatalog.BishopCandleVigil);
            var match = MakeStarted(card, (3, 3), (3, 7));
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.RemainingCost, Is.EqualTo(10 - 3));
            Assert.That(player.HealCount, Is.EqualTo(0));
        }
    }
}
