using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Moves;
using Chess.Core.Pieces;
using Chess.Core.Results;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Matches
{
    public class MatchTests
    {
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>Next の結果を決めた値で返す乱数。どちらが白 (先攻) になるかを固定する。0 なら 1P、1 なら 2P が白。</summary>
        private sealed class FixedRandom : Random
        {
            private readonly int _value;

            public FixedRandom(int value)
            {
                _value = value;
            }

            public override int Next(int maxValue) => _value;
        }

        /// <summary>ターン番号の 10 倍を量にする決め方。何ターン目の量が補充されたかを見分けるため。問い合わせの回数と最大のターン番号も記録する。</summary>
        private sealed class TurnTimesTenSupply : ICostSupply
        {
            public int MaxTurnAsked { get; private set; }

            public int CallCount { get; private set; }

            public int AmountForTurn(int turn)
            {
                CallCount++;
                MaxTurnAsked = Math.Max(MaxTurnAsked, turn);
                return turn * 10;
            }
        }

        /// <summary>
        /// テスト用のカード。番号で見分け、効果を与えた回数と場面を記録する。
        /// 効果を与えられるか (<see cref="Applicable"/>) をテストから切り替えられる。
        /// </summary>
        private sealed class TestCard : SpecialCard
        {
            /// <summary>デッキの中の番号。1P は 1 から、2P は 101 から。</summary>
            public int Number { get; }

            /// <summary>CanApply が返す値。</summary>
            public bool Applicable = true;

            /// <summary>効果を与えた回数。</summary>
            public int AppliedCount;

            /// <summary>最後に効果を与えたときの場面。</summary>
            public CardContext LastContext;

            public TestCard(int number, int cost) : base("仮のカード" + number, cost, DeckType.Common)
            {
                Number = number;
            }

            public override bool CanApply(CardContext context) => Applicable;

            protected override void Apply(CardContext context)
            {
                AppliedCount++;
                LastContext = context;
            }
        }

        /// <summary>山札に入れるカードのコスト。</summary>
        private const int CardCost = 2;

        /// <summary>番号 start から count 枚のカードを作る。</summary>
        private static IEnumerable<TestCard> Cards(int start, int count)
        {
            return Enumerable.Range(start, count).Select(n => new TestCard(n, CardCost)).ToList();
        }

        /// <summary>手札の番号の並び。</summary>
        private static int[] Numbers(IEnumerable<TestCard> hand)
        {
            return hand.Select(c => c.Number).ToArray();
        }

        /// <summary>失敗した操作で変わってはいけない値 (コストの残り・手札・山札・捨て札の枚数) をまとめて取る。</summary>
        private static (int Cost, int Hand, int Deck, int Discard) Snapshot(PlayerState<TestCard> player)
        {
            return (player.RemainingCost, player.Hand.Count, player.DeckCount, player.DiscardCount);
        }

        private Piece _piece1;
        private Piece _piece2;
        private GameBoard _board;

        /// <summary>
        /// 1P の駒を (3, 0)、2P の駒を (3, 7) に置いた盤で試合を作る。デッキは 30 枚 (シード固定でシャッフル)。
        /// 1P の駒は、既定では上下左右と斜めに1マスずつ1コストで動けるキング (#89 の規則)。
        /// </summary>
        private Match<TestCard> Make(int whiteRandom = 0, ICostSupply supply = null, int deckSize = 30, int turnLimit = 15,
            PieceKind kind1 = PieceKind.King)
        {
            var config = new GameConfig(8, 8, 20, turnLimit, false);
            _board = new GameBoard(config);
            _piece1 = new Piece(kind1, PlayerSide.Player1, config);
            _piece2 = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            _board.Place(_piece1, new BoardPosition(3, 0));
            _board.Place(_piece2, new BoardPosition(3, 7));
            return new Match<TestCard>(
                config, _board, _piece1, _piece2,
                new DeckPile<TestCard>(Cards(1, deckSize), new Random(1)),
                new DeckPile<TestCard>(Cards(101, deckSize), new Random(2)),
                supply ?? new FixedCostSupply(3),
                new FixedRandom(whiteRandom));
        }

        private Match<TestCard> MakeStarted(int whiteRandom = 0, ICostSupply supply = null, int deckSize = 30, int turnLimit = 15,
            PieceKind kind1 = PieceKind.King)
        {
            var match = Make(whiteRandom, supply, deckSize, turnLimit, kind1);
            match.Start();
            return match;
        }

        // ---- 作成と開始 ----

        [Test]
        public void 作成_引数がnullなら例外()
        {
            var config = Config;
            var board = new GameBoard(config);
            var p1 = new Piece(PieceKind.Pawn, PlayerSide.Player1, config);
            var p2 = new Piece(PieceKind.Pawn, PlayerSide.Player2, config);
            board.Place(p1, new BoardPosition(0, 0));
            board.Place(p2, new BoardPosition(0, 7));
            DeckPile<TestCard> Deck() => new DeckPile<TestCard>(Cards(1, 30), new Random(1));
            var supply = new FixedCostSupply(3);
            var random = new Random(1);

            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(null, board, p1, p2, Deck(), Deck(), supply, random));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, null, p1, p2, Deck(), Deck(), supply, random));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, board, null, p2, Deck(), Deck(), supply, random));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, board, p1, null, Deck(), Deck(), supply, random));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, board, p1, p2, null, Deck(), supply, random));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, board, p1, p2, Deck(), null, supply, random));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, board, p1, p2, Deck(), Deck(), null, random));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, board, p1, p2, Deck(), Deck(), supply, null));
        }

        [Test]
        public void 作成_駒の持ち主が違えば例外()
        {
            var config = Config;
            var board = new GameBoard(config);
            var p1 = new Piece(PieceKind.Pawn, PlayerSide.Player1, config);
            var p2 = new Piece(PieceKind.Pawn, PlayerSide.Player2, config);
            board.Place(p1, new BoardPosition(0, 0));
            board.Place(p2, new BoardPosition(0, 7));

            Assert.Throws<ArgumentException>(() => new Match<TestCard>(config, board, p2, p1,
                new DeckPile<TestCard>(new TestCard[0], new Random(1)), new DeckPile<TestCard>(new TestCard[0], new Random(1)),
                new FixedCostSupply(3), new Random(1)));
        }

        [Test]
        public void 作成_駒が盤上になければ例外()
        {
            var config = Config;
            var board = new GameBoard(config);
            var p1 = new Piece(PieceKind.Pawn, PlayerSide.Player1, config);
            var p2 = new Piece(PieceKind.Pawn, PlayerSide.Player2, config);
            board.Place(p1, new BoardPosition(0, 0));

            Assert.Throws<ArgumentException>(() => new Match<TestCard>(config, board, p1, p2,
                new DeckPile<TestCard>(new TestCard[0], new Random(1)), new DeckPile<TestCard>(new TestCard[0], new Random(1)),
                new FixedCostSupply(3), new Random(1)));
        }

        [Test]
        public void 開始前_操作すると例外()
        {
            var match = Make();

            Assert.That(match.IsStarted, Is.False);
            Assert.Throws<InvalidOperationException>(() => match.TryMove(PlayerSide.Player1, Direction.Up));
            Assert.Throws<InvalidOperationException>(() => match.TryDraw(PlayerSide.Player1));
            Assert.Throws<InvalidOperationException>(() => match.EndTurn(PlayerSide.Player1));
            Assert.Throws<InvalidOperationException>(() => match.TryUseCard(PlayerSide.Player1, new TestCard(1, 0)));
        }

        [Test]
        public void 開始_2回始めると例外()
        {
            var match = MakeStarted();

            Assert.Throws<InvalidOperationException>(() => match.Start());
        }

        [Test]
        public void 先攻後攻_乱数で白になった方が先攻で手番を持つ()
        {
            var white1 = MakeStarted(whiteRandom: 0);
            Assert.That(white1.FirstPlayer, Is.EqualTo(PlayerSide.Player1));
            Assert.That(white1.SecondPlayer, Is.EqualTo(PlayerSide.Player2));
            Assert.That(white1.ActivePlayer, Is.EqualTo(PlayerSide.Player1));

            var white2 = MakeStarted(whiteRandom: 1);
            Assert.That(white2.FirstPlayer, Is.EqualTo(PlayerSide.Player2));
            Assert.That(white2.ActivePlayer, Is.EqualTo(PlayerSide.Player2));
        }

        /// <summary>先攻を指定して、1P を (3, 0)、2P を (3, 7) に置いた盤で試合を作る。</summary>
        private Match<TestCard> MakeWithFirst(PlayerSide firstPlayer)
        {
            var config = Config;
            _board = new GameBoard(config);
            _piece1 = new Piece(PieceKind.King, PlayerSide.Player1, config);
            _piece2 = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            _board.Place(_piece1, new BoardPosition(3, 0));
            _board.Place(_piece2, new BoardPosition(3, 7));
            return new Match<TestCard>(
                config, _board, _piece1, _piece2,
                new DeckPile<TestCard>(Cards(1, 30), new Random(1)),
                new DeckPile<TestCard>(Cards(101, 30), new Random(2)),
                new FixedCostSupply(3), firstPlayer);
        }

        [Test]
        public void 先攻後攻_先攻を指定して作るとその人が先攻で手番を持つ()
        {
            var first1 = MakeWithFirst(PlayerSide.Player1);
            first1.Start();
            Assert.That(first1.FirstPlayer, Is.EqualTo(PlayerSide.Player1));
            Assert.That(first1.ActivePlayer, Is.EqualTo(PlayerSide.Player1));
            Assert.That(first1.GetPlayer(PlayerSide.Player2).Hand.Count, Is.EqualTo(Config.InitialHandSize + 1));

            var first2 = MakeWithFirst(PlayerSide.Player2);
            first2.Start();
            Assert.That(first2.FirstPlayer, Is.EqualTo(PlayerSide.Player2));
            Assert.That(first2.SecondPlayer, Is.EqualTo(PlayerSide.Player1));
            Assert.That(first2.ActivePlayer, Is.EqualTo(PlayerSide.Player2));
        }

        [Test]
        public void 先攻後攻_定義されていないプレイヤーを先攻に指定すると例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeWithFirst((PlayerSide)99));
        }

        [Test]
        public void 先攻後攻_先攻を指定して作るときも引数がnullなら例外()
        {
            var config = Config;
            var board = new GameBoard(config);
            var p1 = new Piece(PieceKind.Pawn, PlayerSide.Player1, config);
            var p2 = new Piece(PieceKind.Pawn, PlayerSide.Player2, config);
            board.Place(p1, new BoardPosition(0, 0));
            board.Place(p2, new BoardPosition(0, 7));
            DeckPile<TestCard> Deck() => new DeckPile<TestCard>(Cards(1, 30), new Random(1));
            var supply = new FixedCostSupply(3);
            const PlayerSide first = PlayerSide.Player1;

            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(null, board, p1, p2, Deck(), Deck(), supply, first));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, null, p1, p2, Deck(), Deck(), supply, first));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, board, null, p2, Deck(), Deck(), supply, first));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, board, p1, null, Deck(), Deck(), supply, first));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, board, p1, p2, null, Deck(), supply, first));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, board, p1, p2, Deck(), null, supply, first));
            Assert.Throws<ArgumentNullException>(() => new Match<TestCard>(config, board, p1, p2, Deck(), Deck(), null, first));
        }

        [Test]
        public void 開始_先攻に3枚_後攻に1枚多い4枚を配る()
        {
            var match = MakeStarted(whiteRandom: 1);

            Assert.That(match.GetPlayer(PlayerSide.Player2).Hand.Count, Is.EqualTo(3));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand.Count, Is.EqualTo(4));
            Assert.That(match.GetPlayer(PlayerSide.Player2).DeckCount, Is.EqualTo(27));
            Assert.That(match.GetPlayer(PlayerSide.Player1).DeckCount, Is.EqualTo(26));
        }

        [Test]
        public void 開始_配るカードは自分のデッキから引く()
        {
            var match = MakeStarted();

            Assert.That(Numbers(match.GetPlayer(PlayerSide.Player1).Hand), Has.All.InRange(1, 30));
            Assert.That(Numbers(match.GetPlayer(PlayerSide.Player2).Hand), Has.All.InRange(101, 130));
        }

        [Test]
        public void 開始_デッキをシャッフルしてから配る()
        {
            // シャッフルしなければ、山札の一番上 (末尾) の 30, 29, 28 が配られる。
            var match = MakeStarted();

            Assert.That(Numbers(match.GetPlayer(PlayerSide.Player1).Hand), Is.Not.EqualTo(new[] { 30, 29, 28 }));
        }

        [Test]
        public void 開始_先攻の1ターン目のコストが補充され後攻は0のまま()
        {
            var match = MakeStarted(supply: new TurnTimesTenSupply());

            Assert.That(match.TurnNumber, Is.EqualTo(1));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(10));
            Assert.That(match.GetPlayer(PlayerSide.Player2).RemainingCost, Is.EqualTo(0));
        }

        // ---- 手番の交代とコストの補充 ----

        [Test]
        public void 手番を終えると相手の手番になり_相手のコストが補充される()
        {
            var match = MakeStarted(supply: new TurnTimesTenSupply());

            var result = match.EndTurn(PlayerSide.Player1);

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.ActivePlayer, Is.EqualTo(PlayerSide.Player2));
            Assert.That(match.TurnNumber, Is.EqualTo(1));
            Assert.That(match.GetPlayer(PlayerSide.Player2).RemainingCost, Is.EqualTo(10));
        }

        [Test]
        public void 手番の開始時にそのターンの量が補充される()
        {
            var match = MakeStarted(supply: new TurnTimesTenSupply());
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.ActivePlayer, Is.EqualTo(PlayerSide.Player1));
            Assert.That(match.TurnNumber, Is.EqualTo(2));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(20));

            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.GetPlayer(PlayerSide.Player2).RemainingCost, Is.EqualTo(20));
        }

        [Test]
        public void ナイトは手番で使わなかったコストを1まで次の自分の手番に持ち越す()
        {
            var match = MakeStarted(kind1: PieceKind.Knight);
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(4));
        }

        [Test]
        public void ナイトの持ち越した分は1手番の量を超えて使える()
        {
            var match = MakeStarted(kind1: PieceKind.Knight);
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);

            // 量は3だが、持ち越しの1を足して4払える (ナイトの移動は1回2コスト)。
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(4, 2)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(5, 4)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(0));
        }

        [Test]
        public void ナイトは持ち越した分を使わずに終えてもたまらない()
        {
            var match = MakeStarted(kind1: PieceKind.Knight);
            for (var i = 0; i < 2; i++)
            {
                match.EndTurn(PlayerSide.Player1);
                match.EndTurn(PlayerSide.Player2);
            }

            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(4));
        }

        [Test]
        public void ナイト以外は使わなかったコストを持ち越さない()
        {
            var match = MakeStarted(kind1: PieceKind.King);
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(3));
            Assert.That(match.GetPlayer(PlayerSide.Player2).RemainingCost, Is.EqualTo(3));
        }

        [Test]
        public void ナイトの持ち越しは自分のコストにだけ加わる()
        {
            var match = MakeStarted(kind1: PieceKind.Knight);
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.GetPlayer(PlayerSide.Player2).RemainingCost, Is.EqualTo(3));
        }

        [Test]
        public void 手番の開始時にドローのコストが1枚目に戻る()
        {
            var match = MakeStarted(supply: new FixedCostSupply(10));
            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player1).NextDrawCost, Is.EqualTo(Config.ExtraDrawCost));
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.GetPlayer(PlayerSide.Player1).NextDrawCost, Is.EqualTo(Config.FirstDrawCost));
        }

        // ---- 手番でない人の操作 ----

        [Test]
        public void 手番でない人の移動は断り_盤とコストは変わらない()
        {
            var match = MakeStarted();
            match.EndTurn(PlayerSide.Player1);

            var result = match.TryMove(PlayerSide.Player1, Direction.Up);

            Assert.That(result, Is.EqualTo(MatchActionResult.NotYourTurn));
            Assert.That(_board.TryGetPosition(_piece1, out var position) && position == new BoardPosition(3, 0), Is.True);
            Assert.That(match.GetPlayer(PlayerSide.Player2).RemainingCost, Is.EqualTo(3));
        }

        [Test]
        public void 手番でない人のドローは断り_手札は変わらない()
        {
            var match = MakeStarted();

            var result = match.TryDraw(PlayerSide.Player2);

            Assert.That(result, Is.EqualTo(MatchActionResult.NotYourTurn));
            Assert.That(match.GetPlayer(PlayerSide.Player2).Hand.Count, Is.EqualTo(4));
        }

        [Test]
        public void 手番でない人が手番を終えようとしても断る()
        {
            var match = MakeStarted();

            var result = match.EndTurn(PlayerSide.Player2);

            Assert.That(result, Is.EqualTo(MatchActionResult.NotYourTurn));
            Assert.That(match.ActivePlayer, Is.EqualTo(PlayerSide.Player1));
        }

        // ---- 移動とドロー ----

        /// <summary>1P の駒の今のマス。</summary>
        private BoardPosition Piece1Position
        {
            get
            {
                Assert.That(_board.TryGetPosition(_piece1, out var position), Is.True);
                return position;
            }
        }

        [Test]
        public void 移動_行き先を指定すると手番の駒が動きその移動のコストを払う()
        {
            var match = MakeStarted(supply: new FixedCostSupply(5), kind1: PieceKind.Rook);

            var result = match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 3));

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(Piece1Position, Is.EqualTo(new BoardPosition(3, 3)));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(2));
        }

        [Test]
        public void 移動_ナイトは1回につき2払う()
        {
            var match = MakeStarted(kind1: PieceKind.Knight);

            var result = match.TryMoveTo(PlayerSide.Player1, new BoardPosition(4, 2));

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(Piece1Position, Is.EqualTo(new BoardPosition(4, 2)));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(1));
        }

        [Test]
        public void 移動_コストがある限り同じ手番で何回でも移動できる()
        {
            var match = MakeStarted(supply: new FixedCostSupply(3), kind1: PieceKind.Rook);

            // 例: ルークで2マス進み、向きを変えて1マス進むと、合わせて3コスト (docs/design/game-design.md)
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 2)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(4, 2)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(Piece1Position, Is.EqualTo(new BoardPosition(4, 2)));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(0));
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(4, 3)), Is.EqualTo(MatchActionResult.NotEnoughCost));
        }

        [Test]
        public void 移動_手番でない人の行き先指定の移動は断り_位置とコストは変わらない()
        {
            var match = MakeStarted();
            match.EndTurn(PlayerSide.Player1);

            var result = match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 1));

            Assert.That(result, Is.EqualTo(MatchActionResult.NotYourTurn));
            Assert.That(Piece1Position, Is.EqualTo(new BoardPosition(3, 0)));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(3));
            Assert.That(match.GetPlayer(PlayerSide.Player2).RemainingCost, Is.EqualTo(3));
        }

        [Test]
        public void 移動_試合が終わったあとの行き先指定の移動は断り_位置とコストは変わらない()
        {
            var match = MakeStarted();
            _piece2.Health.Damage(20);

            var result = match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 1));

            Assert.That(result, Is.EqualTo(MatchActionResult.MatchOver));
            Assert.That(Piece1Position, Is.EqualTo(new BoardPosition(3, 0)));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(3));
        }

        [TestCase(3, 2)] // キングは2マス先へは行けない
        [TestCase(3, -1)] // 盤の外
        [TestCase(3, 0)] // 自分のいるマス
        [TestCase(3, 7)] // 敵の駒のいるマス
        public void 移動_行けないマスは断り_位置とコストは変わらない(int x, int y)
        {
            var match = MakeStarted();
            var before = Snapshot(match.GetPlayer(PlayerSide.Player1));

            var result = match.TryMoveTo(PlayerSide.Player1, new BoardPosition(x, y));

            Assert.That(result, Is.EqualTo(MatchActionResult.CannotMove));
            Assert.That(Snapshot(match.GetPlayer(PlayerSide.Player1)), Is.EqualTo(before));
            Assert.That(Piece1Position, Is.EqualTo(new BoardPosition(3, 0)));
        }

        [Test]
        public void 移動_途中に駒がいるとその先へは行けない()
        {
            var match = MakeStarted(supply: new FixedCostSupply(10), kind1: PieceKind.Rook);

            // 2P のクイーンが (3, 7) にいるので、その先や上は行けない。手前の (3, 6) までは行ける
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 7)), Is.EqualTo(MatchActionResult.CannotMove));
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 6)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(4));
        }

        [Test]
        public void 移動_コストが足りない行き先は断り_位置とコストは変わらない()
        {
            var match = MakeStarted(supply: new FixedCostSupply(2), kind1: PieceKind.Rook);
            var before = Snapshot(match.GetPlayer(PlayerSide.Player1));

            var result = match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 3));

            Assert.That(result, Is.EqualTo(MatchActionResult.NotEnoughCost));
            Assert.That(Snapshot(match.GetPlayer(PlayerSide.Player1)), Is.EqualTo(before));
            Assert.That(Piece1Position, Is.EqualTo(new BoardPosition(3, 0)));
        }

        [Test]
        public void 移動_ポーンは一番手前の行から前に2マス進み_コストは1()
        {
            var match = MakeStarted(kind1: PieceKind.Pawn);

            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 2)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(2));
        }

        [Test]
        public void 移動_ポーンは一番手前の行を出たあとは前に2マス進めない()
        {
            var match = MakeStarted(supply: new FixedCostSupply(5), kind1: PieceKind.Pawn);
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 1)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.CannotMove));

            // 次の手番になっても、一番手前の行にいなければ1マスだけ
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.CannotMove));
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 2)), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 向き指定の移動_手番の駒が1マス動きコストを払う()
        {
            var match = MakeStarted();

            var result = match.TryMove(PlayerSide.Player1, Direction.Up);

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(Piece1Position, Is.EqualTo(new BoardPosition(3, 1)));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(2));
        }

        [Test]
        public void 向き指定の移動_盤の外へは動けずコストも払わない()
        {
            var match = MakeStarted();
            var before = Snapshot(match.GetPlayer(PlayerSide.Player1));

            var result = match.TryMove(PlayerSide.Player1, Direction.Down);

            Assert.That(result, Is.EqualTo(MatchActionResult.CannotMove));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(3));
            Assert.That(Snapshot(match.GetPlayer(PlayerSide.Player1)), Is.EqualTo(before));
            Assert.That(Piece1Position, Is.EqualTo(new BoardPosition(3, 0)));
        }

        [Test]
        public void 向き指定の移動_コストが足りなければ動かない()
        {
            var match = MakeStarted(supply: new FixedCostSupply(0));
            var before = Snapshot(match.GetPlayer(PlayerSide.Player1));

            var result = match.TryMove(PlayerSide.Player1, Direction.Up);

            Assert.That(result, Is.EqualTo(MatchActionResult.NotEnoughCost));
            Assert.That(Snapshot(match.GetPlayer(PlayerSide.Player1)), Is.EqualTo(before));
            Assert.That(Piece1Position, Is.EqualTo(new BoardPosition(3, 0)));
        }

        [Test]
        public void 向き指定の移動_その駒の規則で1マス先へ行けなければ断る()
        {
            // ナイトは上下左右の隣へは動けない (新しい規則の1マスの移動として扱う、#89)
            var match = MakeStarted(kind1: PieceKind.Knight);

            Assert.That(match.TryMove(PlayerSide.Player1, Direction.Up), Is.EqualTo(MatchActionResult.CannotMove));
            Assert.That(Piece1Position, Is.EqualTo(new BoardPosition(3, 0)));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(3));
        }

        [Test]
        public void 行き先とコスト_コストが足りない行き先も含めて書く()
        {
            var match = MakeStarted(supply: new FixedCostSupply(1), kind1: PieceKind.Knight);
            var results = new List<MoveOption> { new MoveOption(new BoardPosition(0, 0), 9) };

            match.GetMoveOptions(results);

            Assert.That(results, Is.EquivalentTo(new[]
            {
                new MoveOption(new BoardPosition(2, 2), 2), new MoveOption(new BoardPosition(4, 2), 2),
                new MoveOption(new BoardPosition(1, 1), 2), new MoveOption(new BoardPosition(5, 1), 2),
            }));
        }

        [Test]
        public void 行き先とコスト_試合の前後は空()
        {
            var before = Make();
            var results = new List<MoveOption> { new MoveOption(new BoardPosition(0, 0), 9) };
            before.GetMoveOptions(results);
            Assert.That(results, Is.Empty);

            var over = MakeStarted();
            _piece2.Health.Damage(20);
            results.Add(new MoveOption(new BoardPosition(0, 0), 9));
            over.GetMoveOptions(results);
            Assert.That(results, Is.Empty);
        }

        [Test]
        public void 移動できるマス_手番の駒の移動先を書く()
        {
            var match = MakeStarted();
            var results = new List<BoardPosition>();

            match.GetMovablePositions(results);

            Assert.That(results, Is.EquivalentTo(new[]
            {
                new BoardPosition(3, 1), new BoardPosition(2, 0), new BoardPosition(4, 0),
                new BoardPosition(2, 1), new BoardPosition(4, 1),
            }));
        }

        [Test]
        public void 移動できるマス_残りのコストで払える行き先だけを書く()
        {
            var match = MakeStarted(supply: new FixedCostSupply(2), kind1: PieceKind.Rook);
            var results = new List<BoardPosition>();

            match.GetMovablePositions(results);

            Assert.That(results, Is.EquivalentTo(new[]
            {
                new BoardPosition(3, 1), new BoardPosition(3, 2),
                new BoardPosition(2, 0), new BoardPosition(1, 0),
                new BoardPosition(4, 0), new BoardPosition(5, 0),
            }));
        }

        [Test]
        public void 移動できるマス_コストが足りなければ空()
        {
            var match = MakeStarted(supply: new FixedCostSupply(0));
            var results = new List<BoardPosition> { new BoardPosition(0, 0) };

            match.GetMovablePositions(results);

            Assert.That(results, Is.Empty);
        }

        [Test]
        public void 移動できるマス_移動して使い切ると空になるが行き先とコストは残る()
        {
            var match = MakeStarted(supply: new FixedCostSupply(1));
            Assert.That(match.TryMove(PlayerSide.Player1, Direction.Up), Is.EqualTo(MatchActionResult.Success));
            var positions = new List<BoardPosition>();
            var options = new List<MoveOption>();

            match.GetMovablePositions(positions);
            match.GetMoveOptions(options);

            Assert.That(positions, Is.Empty);
            Assert.That(options, Is.Not.Empty);
        }

        [Test]
        public void ドロー_手番の人がコストを払って引く()
        {
            var match = MakeStarted();

            var result = match.TryDraw(PlayerSide.Player1);

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand.Count, Is.EqualTo(4));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(3 - Config.FirstDrawCost));
        }

        [Test]
        public void ドロー_手札が上限なら引けない()
        {
            var match = MakeStarted(supply: new FixedCostSupply(10));
            match.TryDraw(PlayerSide.Player1);
            match.TryDraw(PlayerSide.Player1);
            var before = Snapshot(match.GetPlayer(PlayerSide.Player1));

            var result = match.TryDraw(PlayerSide.Player1);

            Assert.That(result, Is.EqualTo(MatchActionResult.HandFull));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand.Count, Is.EqualTo(Config.HandLimit));
            Assert.That(Snapshot(match.GetPlayer(PlayerSide.Player1)), Is.EqualTo(before));
        }

        [Test]
        public void ドロー_コストが足りなければ引けない()
        {
            var match = MakeStarted(supply: new FixedCostSupply(0));
            var before = Snapshot(match.GetPlayer(PlayerSide.Player1));

            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.NotEnoughCost));
            Assert.That(Snapshot(match.GetPlayer(PlayerSide.Player1)), Is.EqualTo(before));
        }

        [Test]
        public void ドロー_引けるカードがなければ引けない()
        {
            var match = MakeStarted(deckSize: 3);
            var before = Snapshot(match.GetPlayer(PlayerSide.Player1));

            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.NoCards));
            Assert.That(Snapshot(match.GetPlayer(PlayerSide.Player1)), Is.EqualTo(before));
        }

        // ---- カードの使用 ----

        [Test]
        public void カード使用_手番の人がコストを払って使い自分の駒と盤に効果を与える()
        {
            var match = MakeStarted();
            var player = match.GetPlayer(PlayerSide.Player1);
            var card = player.Hand[0];

            var result = match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.RemainingCost, Is.EqualTo(3 - CardCost));
            Assert.That(player.Hand, Does.Not.Contain(card));
            Assert.That(player.DiscardCount, Is.EqualTo(1));
            Assert.That(card.AppliedCount, Is.EqualTo(1));
            Assert.That(card.LastContext.User, Is.SameAs(_piece1));
            Assert.That(card.LastContext.Board, Is.SameAs(_board));
        }

        [Test]
        public void カード使用_後攻の手番では後攻の駒に効果を与える()
        {
            var match = MakeStarted();
            match.EndTurn(PlayerSide.Player1);
            var card = match.GetPlayer(PlayerSide.Player2).Hand[0];

            var result = match.TryUseCard(PlayerSide.Player2, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(card.LastContext.User, Is.SameAs(_piece2));
        }

        [Test]
        public void カード使用_手番でない人は断り_手札もコストも変わらず効果も与えない()
        {
            var match = MakeStarted();
            match.EndTurn(PlayerSide.Player1);
            var player1 = match.GetPlayer(PlayerSide.Player1);
            var card = player1.Hand[0];
            var before = Snapshot(player1);

            var result = match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.NotYourTurn));
            Assert.That(Snapshot(player1), Is.EqualTo(before));
            Assert.That(card.AppliedCount, Is.EqualTo(0));
        }

        [Test]
        public void カード使用_決着のあとは断り_手札もコストも変わらず効果も与えない()
        {
            var match = MakeStarted();
            _piece2.Health.Damage(20);
            var player1 = match.GetPlayer(PlayerSide.Player1);
            var card = player1.Hand[0];
            var before = Snapshot(player1);

            var result = match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.MatchOver));
            Assert.That(Snapshot(player1), Is.EqualTo(before));
            Assert.That(card.AppliedCount, Is.EqualTo(0));
        }

        [Test]
        public void カード使用_打ち切りのあとは断る()
        {
            var match = MakeStarted();
            EndTurns(match, 30);
            var second = match.GetPlayer(match.SecondPlayer);
            var card = second.Hand[0];
            var before = Snapshot(second);

            var result = match.TryUseCard(match.SecondPlayer, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.MatchOver));
            Assert.That(Snapshot(second), Is.EqualTo(before));
            Assert.That(card.AppliedCount, Is.EqualTo(0));
        }

        [Test]
        public void カード使用_手札にないカードは使えない()
        {
            var match = MakeStarted();
            var player1 = match.GetPlayer(PlayerSide.Player1);
            // 相手の手札のカードは、自分の手札にはない
            var card = match.GetPlayer(PlayerSide.Player2).Hand[0];
            var before = Snapshot(player1);

            var result = match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.NotInHand));
            Assert.That(Snapshot(player1), Is.EqualTo(before));
            Assert.That(card.AppliedCount, Is.EqualTo(0));
        }

        [Test]
        public void カード使用_コストが足りなければ使えない()
        {
            var match = MakeStarted(supply: new FixedCostSupply(CardCost - 1));
            var player1 = match.GetPlayer(PlayerSide.Player1);
            var card = player1.Hand[0];
            var before = Snapshot(player1);

            var result = match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.NotEnoughCost));
            Assert.That(Snapshot(player1), Is.EqualTo(before));
            Assert.That(card.AppliedCount, Is.EqualTo(0));
        }

        [Test]
        public void カード使用_効果を与えられないカードは使えない()
        {
            var match = MakeStarted();
            var player1 = match.GetPlayer(PlayerSide.Player1);
            var card = player1.Hand[0];
            card.Applicable = false;
            var before = Snapshot(player1);

            var result = match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(Snapshot(player1), Is.EqualTo(before));
            Assert.That(card.AppliedCount, Is.EqualTo(0));
        }

        [Test]
        public void カード使用_カードがnullなら例外()
        {
            var match = MakeStarted();

            Assert.Throws<ArgumentNullException>(() => match.TryUseCard(PlayerSide.Player1, null));
        }

        // ---- 体力 0 での決着 ----

        [Test]
        public void 体力0_2Pの駒の体力が0になったら1Pの勝ちで試合が終わる()
        {
            var match = MakeStarted();

            _piece2.Health.Damage(20);

            Assert.That(match.IsOver, Is.True);
            Assert.That(match.Result.Outcome, Is.EqualTo(MatchOutcome.Player1Won));
            Assert.That(match.Result.Reason, Is.EqualTo(MatchEndReason.PieceDefeated));
        }

        [Test]
        public void 体力0_1Pの駒の体力が0になったら2Pの勝ち()
        {
            var match = MakeStarted();

            _piece1.Health.Damage(25);

            Assert.That(match.Result.Outcome, Is.EqualTo(MatchOutcome.Player2Won));
        }

        [Test]
        public void 体力0_同時に0になったら引き分け()
        {
            var match = MakeStarted();

            _piece1.Health.Damage(20);
            _piece2.Health.Damage(20);

            Assert.That(match.Result.Outcome, Is.EqualTo(MatchOutcome.Draw));
            Assert.That(match.Result.Reason, Is.EqualTo(MatchEndReason.PieceDefeated));
        }

        [Test]
        public void 決着のあとは移動もドローも手番の終了も断る()
        {
            var match = MakeStarted();
            _piece2.Health.Damage(20);

            Assert.That(match.TryMove(PlayerSide.Player1, Direction.Up), Is.EqualTo(MatchActionResult.MatchOver));
            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.MatchOver));
            Assert.That(match.EndTurn(PlayerSide.Player1), Is.EqualTo(MatchActionResult.MatchOver));
            Assert.That(match.ActivePlayer, Is.EqualTo(PlayerSide.Player1));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(3));
        }

        [Test]
        public void 決着のあとは移動できるマスは空()
        {
            var match = MakeStarted();
            _piece2.Health.Damage(20);
            var results = new List<BoardPosition>();

            match.GetMovablePositions(results);

            Assert.That(results, Is.Empty);
        }

        [Test]
        public void 決着前は試合が続く()
        {
            var match = MakeStarted();
            _piece2.Health.Damage(19);

            Assert.That(match.IsOver, Is.False);
            Assert.That(match.Result.Outcome, Is.EqualTo(MatchOutcome.InProgress));
        }

        // ---- 打ち切り ----

        /// <summary>手番を、終えた回数だけ進める。手番の人が終える。</summary>
        private static void EndTurns(Match<TestCard> match, int count)
        {
            for (var i = 0; i < count; i++)
            {
                Assert.That(match.EndTurn(match.ActivePlayer), Is.EqualTo(MatchActionResult.Success));
            }
        }

        [Test]
        public void 打ち切り_後攻の15回目の手番を終えるまでは続く()
        {
            var match = MakeStarted();

            EndTurns(match, 29);

            Assert.That(match.IsOver, Is.False);
            Assert.That(match.TurnNumber, Is.EqualTo(15));
            Assert.That(match.ActivePlayer, Is.EqualTo(match.SecondPlayer));
        }

        [Test]
        public void 打ち切り_相手をより低くまで削った方の勝ち()
        {
            var match = MakeStarted();
            _piece1.Health.Damage(5);
            _piece2.Health.Damage(8);

            EndTurns(match, 30);

            Assert.That(match.IsOver, Is.True);
            Assert.That(match.Result.Outcome, Is.EqualTo(MatchOutcome.Player1Won));
            Assert.That(match.Result.Reason, Is.EqualTo(MatchEndReason.TurnLimit));
            Assert.That(match.EndTurn(match.ActivePlayer), Is.EqualTo(MatchActionResult.MatchOver));
        }

        [Test]
        public void 打ち切り_回復しても削られた記録で比べる()
        {
            var match = MakeStarted();
            // 1P の駒は 4 まで削られたあと 20 に戻った。2P の駒は 12 のまま。今の体力なら 1P の方が多いが、最低値では 1P の方が削られている。
            _piece1.Health.Damage(16);
            _piece1.Health.Heal(16);
            _piece2.Health.Damage(8);

            EndTurns(match, 30);

            Assert.That(match.Result.Outcome, Is.EqualTo(MatchOutcome.Player2Won));
        }

        [Test]
        public void 打ち切り_最低値が同じなら引き分け()
        {
            var match = MakeStarted();
            _piece1.Health.Damage(6);
            _piece2.Health.Damage(6);
            _piece2.Health.Heal(2);

            EndTurns(match, 30);

            Assert.That(match.Result.Outcome, Is.EqualTo(MatchOutcome.Draw));
            Assert.That(match.Result.Reason, Is.EqualTo(MatchEndReason.TurnLimit));
        }

        [Test]
        public void 打ち切り_ターン数は設定から取る()
        {
            var match = MakeStarted(turnLimit: 2);

            EndTurns(match, 3);
            Assert.That(match.IsOver, Is.False);

            EndTurns(match, 1);

            Assert.That(match.TurnLimit, Is.EqualTo(2));
            Assert.That(match.IsOver, Is.True);
        }

        [Test]
        public void 打ち切り_最後の手番を終えたあとは次の手番を始めずコストも補充しない()
        {
            var supply = new TurnTimesTenSupply();
            var match = MakeStarted(supply: supply);
            EndTurns(match, 29);
            // 後攻が最後の手番でコストを使っておく。手番を始め直すと残りが補充されて戻るので、補充の有無を見分けられる。
            Assert.That(match.TryDraw(match.SecondPlayer), Is.EqualTo(MatchActionResult.Success));
            var firstCost = match.GetPlayer(match.FirstPlayer).RemainingCost;
            var secondCost = match.GetPlayer(match.SecondPlayer).RemainingCost;
            var callsBefore = supply.CallCount;

            EndTurns(match, 1);

            Assert.That(match.IsOver, Is.True);
            Assert.That(supply.CallCount, Is.EqualTo(callsBefore));
            Assert.That(supply.MaxTurnAsked, Is.EqualTo(15));
            Assert.That(match.GetPlayer(match.FirstPlayer).RemainingCost, Is.EqualTo(firstCost));
            Assert.That(match.GetPlayer(match.SecondPlayer).RemainingCost, Is.EqualTo(secondCost));
        }
    }
}
