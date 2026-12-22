using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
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

        /// <summary>失敗した操作で変わってはいけない値 (コストの残り・手札・山札の枚数) をまとめて取る。</summary>
        private static (int Cost, int Hand, int Deck) Snapshot(PlayerState<int> player)
        {
            return (player.RemainingCost, player.Hand.Count, player.DeckCount);
        }

        private Piece _piece1;
        private Piece _piece2;
        private GameBoard _board;

        /// <summary>
        /// 1P の駒を (3, 0)、2P の駒を (3, 7) に置いた盤で試合を作る。デッキは 30 枚 (シード固定でシャッフル)。
        /// </summary>
        private Match<int> Make(int whiteRandom = 0, ICostSupply supply = null, int deckSize = 30, int turnLimit = 15)
        {
            var config = new GameConfig(8, 8, 20, turnLimit, false);
            _board = new GameBoard(config);
            _piece1 = new Piece(PieceKind.Knight, PlayerSide.Player1, config);
            _piece2 = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            _board.Place(_piece1, new BoardPosition(3, 0));
            _board.Place(_piece2, new BoardPosition(3, 7));
            return new Match<int>(
                config, _board, _piece1, _piece2,
                new DeckPile<int>(Enumerable.Range(1, deckSize), new Random(1)),
                new DeckPile<int>(Enumerable.Range(101, deckSize), new Random(2)),
                supply ?? new FixedCostSupply(3),
                new FixedRandom(whiteRandom));
        }

        private Match<int> MakeStarted(int whiteRandom = 0, ICostSupply supply = null, int deckSize = 30, int turnLimit = 15)
        {
            var match = Make(whiteRandom, supply, deckSize, turnLimit);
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
            DeckPile<int> Deck() => new DeckPile<int>(Enumerable.Range(1, 30), new Random(1));
            var supply = new FixedCostSupply(3);
            var random = new Random(1);

            Assert.Throws<ArgumentNullException>(() => new Match<int>(null, board, p1, p2, Deck(), Deck(), supply, random));
            Assert.Throws<ArgumentNullException>(() => new Match<int>(config, null, p1, p2, Deck(), Deck(), supply, random));
            Assert.Throws<ArgumentNullException>(() => new Match<int>(config, board, null, p2, Deck(), Deck(), supply, random));
            Assert.Throws<ArgumentNullException>(() => new Match<int>(config, board, p1, null, Deck(), Deck(), supply, random));
            Assert.Throws<ArgumentNullException>(() => new Match<int>(config, board, p1, p2, null, Deck(), supply, random));
            Assert.Throws<ArgumentNullException>(() => new Match<int>(config, board, p1, p2, Deck(), null, supply, random));
            Assert.Throws<ArgumentNullException>(() => new Match<int>(config, board, p1, p2, Deck(), Deck(), null, random));
            Assert.Throws<ArgumentNullException>(() => new Match<int>(config, board, p1, p2, Deck(), Deck(), supply, null));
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

            Assert.Throws<ArgumentException>(() => new Match<int>(config, board, p2, p1,
                new DeckPile<int>(new int[0], new Random(1)), new DeckPile<int>(new int[0], new Random(1)),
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

            Assert.Throws<ArgumentException>(() => new Match<int>(config, board, p1, p2,
                new DeckPile<int>(new int[0], new Random(1)), new DeckPile<int>(new int[0], new Random(1)),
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

            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand, Has.All.InRange(1, 30));
            Assert.That(match.GetPlayer(PlayerSide.Player2).Hand, Has.All.InRange(101, 130));
        }

        [Test]
        public void 開始_デッキをシャッフルしてから配る()
        {
            // シャッフルしなければ、山札の一番上 (末尾) の 30, 29, 28 が配られる。
            var match = MakeStarted();

            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand, Is.Not.EqualTo(new[] { 30, 29, 28 }));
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

        [Test]
        public void 移動_手番の駒が動きコストを払う()
        {
            var match = MakeStarted();

            var result = match.TryMove(PlayerSide.Player1, Direction.Up);

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(_board.TryGetPosition(_piece1, out var position), Is.True);
            Assert.That(position, Is.EqualTo(new BoardPosition(3, 1)));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(3 - TurnActions.MoveCost));
        }

        [Test]
        public void 移動_盤の外へは動けずコストも払わない()
        {
            var match = MakeStarted();
            var before = Snapshot(match.GetPlayer(PlayerSide.Player1));

            var result = match.TryMove(PlayerSide.Player1, Direction.Down);

            Assert.That(result, Is.EqualTo(MatchActionResult.CannotMove));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(3));
            Assert.That(Snapshot(match.GetPlayer(PlayerSide.Player1)), Is.EqualTo(before));
            Assert.That(_board.TryGetPosition(_piece1, out var position) && position == new BoardPosition(3, 0), Is.True);
        }

        [Test]
        public void 移動_コストが足りなければ動かない()
        {
            var match = MakeStarted(supply: new FixedCostSupply(0));
            var before = Snapshot(match.GetPlayer(PlayerSide.Player1));

            var result = match.TryMove(PlayerSide.Player1, Direction.Up);

            Assert.That(result, Is.EqualTo(MatchActionResult.NotEnoughCost));
            Assert.That(Snapshot(match.GetPlayer(PlayerSide.Player1)), Is.EqualTo(before));
            Assert.That(_board.TryGetPosition(_piece1, out var position) && position == new BoardPosition(3, 0), Is.True);
        }

        [Test]
        public void 移動できるマス_手番の駒の移動先を書く()
        {
            var match = MakeStarted();
            var results = new List<BoardPosition>();

            match.GetMovablePositions(results);

            Assert.That(results, Is.EquivalentTo(new[] { new BoardPosition(3, 1), new BoardPosition(2, 0), new BoardPosition(4, 0) }));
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
        private static void EndTurns(Match<int> match, int count)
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
