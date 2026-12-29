using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Moves;
using Chess.Core.Pieces;
using Chess.Core.Timings;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// 移動補助カードの行き先の選び方 (カードが出す候補のマスから選ぶ、docs/decisions/0024) と、カードによる移動の扱いのテスト (#109)
    /// 候補の問い合わせ (Match.GetCardDestinations)、カード + 行き先の使い方 (Match.TryUseCard)、移動のコスト、
    /// ポーンの一番手前の行、この手番の移動の回数、移動のタイミング (docs/decisions/0025) を確かめる
    /// </summary>
    public class MoveCardTests
    {
        /// <summary>8×8 の標準の設定</summary>
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>1P の駒</summary>
        private Piece _piece1;

        /// <summary>2P の駒</summary>
        private Piece _piece2;

        /// <summary>移動のタイミングを記録し、移動開始時に決めたマスへの移動を断る処理</summary>
        private sealed class MoveLogRule : TimingRule
        {
            /// <summary>呼ばれた順の記録</summary>
            public readonly List<string> Log = new List<string>();

            /// <summary>移動開始時に断る行き先 なければ null</summary>
            public BoardPosition? Refuse;

            /// <summary>移動開始時に断る</summary>
            public override void OnMoveStart(MoveStartArgs args)
            {
                if (Refuse.HasValue && args.Destination == Refuse.Value)
                {
                    args.Cancel();
                }
            }

            /// <summary>入ったマスを記録する</summary>
            public override void OnMoving(MovingArgs args) => Log.Add("Moving " + args.Kind + " " + args.Square);

            /// <summary>止まったマスと払ったコストを記録する</summary>
            public override void OnMoveEnd(MoveEndArgs args) => Log.Add("MoveEnd " + args.Kind + " " + args.From + "->" + args.Destination + " " + args.PaidCost);
        }

        /// <summary>
        /// 1P (kind1) を p1、2P (キング) を p2 に置き、1P が先攻の試合を始める
        /// 山札はシャッフルせず末尾から配るので、1P の手札の末尾に cards が入る コストは毎手番 10
        /// </summary>
        private Match<Card> MakeStarted(PieceKind kind1, (int X, int Y) p1, (int X, int Y) p2, IEnumerable<Card> cards, params TimingRule[] rules)
        {
            var board = new GameBoard(Config);
            _piece1 = new Piece(kind1, PlayerSide.Player1, Config);
            _piece2 = new Piece(PieceKind.King, PlayerSide.Player2, Config);
            board.Place(_piece1, new BoardPosition(p1.X, p1.Y));
            board.Place(_piece2, new BoardPosition(p2.X, p2.Y));
            var match = new Match<Card>(Config, board, _piece1, _piece2,
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10).Concat(cards), new CardEffectTests.NoShuffleRandom()),
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10), new CardEffectTests.NoShuffleRandom()),
                new FixedCostSupply(10), PlayerSide.Player1, rules);
            match.Start();
            return match;
        }

        /// <summary>1P (キング) を (3, 3)、2P (キング) を (7, 7) に置き、1P の手札に card を入れて始める</summary>
        private Match<Card> MakeStarted(Card card, params TimingRule[] rules)
        {
            return MakeStarted(PieceKind.King, (3, 3), (7, 7), new[] { card }, rules);
        }

        /// <summary>手番の人がカードで行ける候補のマス</summary>
        private static List<BoardPosition> Destinations(Match<Card> match, Card card)
        {
            var results = new List<BoardPosition>();
            match.GetCardDestinations(card, results);
            return results;
        }

        /// <summary>駒の今のマス</summary>
        private static BoardPosition PositionOf(Match<Card> match, Piece piece)
        {
            match.Board.TryGetPosition(piece, out var position);
            return position;
        }

        /// <summary>失敗した操作で変わってはいけない値をまとめて取る</summary>
        private (int Cost, int Hand, int Discard, BoardPosition Position) Snapshot(Match<Card> match)
        {
            var player = match.GetPlayer(PlayerSide.Player1);
            return (player.RemainingCost, player.Hand.Count, player.DiscardCount, PositionOf(match, _piece1));
        }

        /// <summary>鉄の轍 (上下左右に 3 マスまで、途中の駒で止まる)</summary>
        private static Card IronRuts => CardCatalog.Get(CardCatalog.RookIronRuts);

        /// <summary>渡し舟 (上下左右の 2 マス先、飛び越える)</summary>
        private static Card Ferry => CardCatalog.Get(CardCatalog.CommonFerry);

        /// <summary>行軍の太鼓 (斜め前の左右へ 1 マス、そのあと 1 枚引く)</summary>
        private static Card WarDrum => CardCatalog.Get(CardCatalog.PawnWarDrum);

        // ---- 候補と使い方 ----

        [Test]
        public void 候補のマスを渡すとカードのコストを払って駒が動く()
        {
            var match = MakeStarted(IronRuts);
            var before = Snapshot(match);

            Assert.That(Destinations(match, IronRuts), Does.Contain(new BoardPosition(3, 6)));
            Assert.That(match.TryUseCard(PlayerSide.Player1, IronRuts, new BoardPosition(3, 6)), Is.EqualTo(MatchActionResult.Success));

            var after = Snapshot(match);
            Assert.That(after.Position, Is.EqualTo(new BoardPosition(3, 6)));
            Assert.That(after.Hand, Is.EqualTo(before.Hand - 1));
            Assert.That(after.Discard, Is.EqualTo(before.Discard + 1));
        }

        [Test]
        public void 通常の移動のコストは払わずカードのコストだけを払う()
        {
            var match = MakeStarted(IronRuts);
            var before = Snapshot(match);

            // 通常の移動で 3 マス進むと 3 かかるが、カードの移動はカードのコスト (1) だけ
            Assert.That(match.TryUseCard(PlayerSide.Player1, IronRuts, new BoardPosition(3, 6)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(Snapshot(match).Cost, Is.EqualTo(before.Cost - IronRuts.Cost));
        }

        [Test]
        public void 候補にないマスを渡すと使えず_手札もコストも駒も変わらない()
        {
            var match = MakeStarted(IronRuts);
            var before = Snapshot(match);

            // 4 マス先・斜め・盤の外・自分のマスは候補にない
            Assert.That(match.TryUseCard(PlayerSide.Player1, IronRuts, new BoardPosition(3, 7)), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryUseCard(PlayerSide.Player1, IronRuts, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryUseCard(PlayerSide.Player1, IronRuts, new BoardPosition(3, -1)), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryUseCard(PlayerSide.Player1, IronRuts, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(Snapshot(match), Is.EqualTo(before));
        }

        [Test]
        public void 行き先を選ぶカードを行き先なしで使うと使えず_何も変わらない()
        {
            var match = MakeStarted(IronRuts);
            var before = Snapshot(match);

            Assert.That(match.TryUseCard(PlayerSide.Player1, IronRuts), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(Snapshot(match), Is.EqualTo(before));
        }

        [Test]
        public void 行き先を選ばないカードに行き先を渡すと使えず_何も変わらない()
        {
            var well = CardCatalog.Get(CardCatalog.CommonVillageWell);
            var match = MakeStarted(well);
            var before = Snapshot(match);

            Assert.That(well.UsesDestination, Is.False);
            Assert.That(Destinations(match, well), Is.Empty);
            Assert.That(match.TryUseCard(PlayerSide.Player1, well, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(Snapshot(match), Is.EqualTo(before));
        }

        [Test]
        public void 候補が1つもないときは使えない()
        {
            // (0, 0) の 1P から、上と右の 2 マス先 (渡し舟の候補) をどちらもふさぐ 下と左は盤の外
            var match = MakeStarted(PieceKind.King, (0, 0), (0, 2), new[] { Ferry });
            match.Board.Place(new Piece(PieceKind.King, PlayerSide.Player2, Config), new BoardPosition(2, 0));
            var context = new CardContext(Ferry, match.GetPlayer(PlayerSide.Player1), match.GetPlayer(PlayerSide.Player2), match.Board);
            var before = Snapshot(match);

            Assert.That(Destinations(match, Ferry), Is.Empty);
            Assert.That(Ferry.CanApply(context), Is.False);
            Assert.That(match.TryUseCard(PlayerSide.Player1, Ferry, new BoardPosition(0, 2)), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(Snapshot(match), Is.EqualTo(before));
        }

        [Test]
        public void 候補があれば行き先を選ぶ前でも使えるカードとして見える()
        {
            var match = MakeStarted(Ferry);
            var context = new CardContext(Ferry, match.GetPlayer(PlayerSide.Player1), match.GetPlayer(PlayerSide.Player2), match.Board);

            Assert.That(Ferry.CanApply(context), Is.True);
        }

        [Test]
        public void 候補は手番の人の駒から出し_手番でない人は使えない()
        {
            var match = MakeStarted(IronRuts);
            match.EndTurn(PlayerSide.Player1);

            // 2P の手番では、手番の人 (2P) の駒から候補を出す
            var destinations = Destinations(match, IronRuts);
            Assert.That(destinations, Does.Contain(new BoardPosition(7, 4)));
            Assert.That(destinations, Does.Not.Contain(new BoardPosition(3, 4)));
            Assert.That(match.TryUseCard(PlayerSide.Player1, IronRuts, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.NotYourTurn));
        }

        [Test]
        public void 手札にないカードは行き先が候補でも使えない()
        {
            var match = MakeStarted(IronRuts);
            var before = Snapshot(match);

            Assert.That(match.TryUseCard(PlayerSide.Player1, Ferry, new BoardPosition(3, 5)), Is.EqualTo(MatchActionResult.NotInHand));

            Assert.That(Snapshot(match), Is.EqualTo(before));
        }

        // ---- ポーンの一番手前の行 (#123) ----

        [Test]
        public void カードで一番手前の行から出たポーンは前に1マスだけ進める()
        {
            // ポーンが前に2マス進めるかは今いる行で決まる (#123)。行軍の太鼓で一番手前の行 (1P は Y=0) を出る
            var match = MakeStarted(PieceKind.Pawn, (3, 0), (7, 7), new[] { WarDrum });
            var options = new List<MoveOption>();
            match.GetMoveOptions(options);
            Assert.That(options.Select(o => o.Destination), Does.Contain(new BoardPosition(3, 2)));

            Assert.That(match.TryUseCard(PlayerSide.Player1, WarDrum, new BoardPosition(4, 1)), Is.EqualTo(MatchActionResult.Success));

            match.GetMoveOptions(options);
            Assert.That(options.Select(o => o.Destination), Does.Contain(new BoardPosition(4, 2)));
            Assert.That(options.Select(o => o.Destination), Does.Not.Contain(new BoardPosition(4, 3)));
        }

        // ---- この手番の移動 (回数の数え方は MoveCountTests) ----

        [Test]
        public void カードで移動したあとは風車への突撃のダメージが増える()
        {
            var windmill = CardCatalog.Get(CardCatalog.KnightWindmill);
            // 1P を (3, 3) から (3, 4) へ動かすと、2P の (3, 6) が前方 2 マス目に入る
            var match = MakeStarted(PieceKind.King, (3, 3), (3, 6), new Card[] { IronRuts, windmill });

            Assert.That(match.TryUseCard(PlayerSide.Player1, IronRuts, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, windmill), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece2.Health.Current, Is.EqualTo(Config.MaxHealth - 4));
        }

        // ---- タイミング ----

        [Test]
        public void まっすぐなカードの移動は入ったマスごとに移動中を呼び_移動の種類はカード()
        {
            var rule = new MoveLogRule();
            var match = MakeStarted(IronRuts, rule);

            Assert.That(match.TryUseCard(PlayerSide.Player1, IronRuts, new BoardPosition(3, 6)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(rule.Log, Is.EqualTo(new[]
            {
                "Moving Card (3, 4)", "Moving Card (3, 5)", "Moving Card (3, 6)", "MoveEnd Card (3, 3)->(3, 6) 0",
            }));
        }

        [Test]
        public void 飛び越えるカードの移動は止まるマスだけ移動中を呼ぶ()
        {
            var rule = new MoveLogRule();
            var match = MakeStarted(Ferry, rule);

            Assert.That(match.TryUseCard(PlayerSide.Player1, Ferry, new BoardPosition(3, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(rule.Log, Is.EqualTo(new[] { "Moving Card (3, 5)", "MoveEnd Card (3, 3)->(3, 5) 0" }));
        }

        [Test]
        public void 移動開始時の処理が断る行き先は候補に出ず_選んでも使えない()
        {
            var rule = new MoveLogRule { Refuse = new BoardPosition(3, 5) };
            var match = MakeStarted(Ferry, rule);
            var before = Snapshot(match);

            Assert.That(Destinations(match, Ferry), Does.Not.Contain(new BoardPosition(3, 5)));
            Assert.That(Destinations(match, Ferry), Does.Contain(new BoardPosition(5, 3)));
            Assert.That(match.TryUseCard(PlayerSide.Player1, Ferry, new BoardPosition(3, 5)), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(Snapshot(match), Is.EqualTo(before));
            Assert.That(rule.Log, Is.Empty);
        }

        // ---- 試合の外の場面 ----

        [Test]
        public void 試合の外の場面でも候補のマスを出せる()
        {
            var board = new GameBoard(Config);
            var piece = new Piece(PieceKind.King, PlayerSide.Player1, Config);
            board.Place(piece, new BoardPosition(0, 0));
            var context = new CardContext(piece, board);
            var results = new List<BoardPosition>();

            Ferry.GetDestinations(context, results);

            Assert.That(results, Is.EquivalentTo(new[] { new BoardPosition(0, 2), new BoardPosition(2, 0) }));
        }
    }
}
