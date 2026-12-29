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
    /// 千鳥足の行軍の 2 段階の移動 (続きの移動) のテスト (#109、docs/decisions/0028)
    /// 使うと 1 回目だけ動き、次の操作で 2 回目の行き先を選ぶか止める 選ぶか止めるまで、ほかの操作はできない (ユーザーの判断)
    /// </summary>
    public class FollowUpMoveTests
    {
        /// <summary>8×8 の標準の設定</summary>
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>千鳥足の行軍</summary>
        private static Card Zigzag => CardCatalog.Get(CardCatalog.PawnZigzagMarch);

        /// <summary>1P の駒</summary>
        private Piece _piece1;

        /// <summary>2P の駒</summary>
        private Piece _piece2;

        /// <summary>移動のタイミングとカード効果適用終了時を記録し、移動開始時に決めたマスへの移動を断る処理</summary>
        private sealed class LogRule : TimingRule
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

            /// <summary>止まったマスを記録する</summary>
            public override void OnMoveEnd(MoveEndArgs args) => Log.Add("MoveEnd " + args.Kind + " " + args.Destination);

            /// <summary>カード効果適用終了時を記録する</summary>
            public override void OnCardEffectEnd(CardEffectEndArgs args) => Log.Add("CardEffectEnd " + args.Card.Name);
        }

        /// <summary>
        /// 1P (キング) を p1、2P (キング) を p2 に置き、first が先攻の試合を始める
        /// 山札はシャッフルせず末尾から配るので、両者の手札の末尾に cards が入る (仮の札も手札に残る) コストは毎手番 10
        /// </summary>
        private Match<Card> MakeStarted((int X, int Y) p1, (int X, int Y) p2, PlayerSide first, Card[] cards, params TimingRule[] rules)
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

        /// <summary>1P (キング) を (3, 3)、2P (キング) を (7, 7) に置き、1P の手札に千鳥足の行軍を入れて始める</summary>
        private Match<Card> MakeStarted(params TimingRule[] rules)
        {
            return MakeStarted((3, 3), (7, 7), PlayerSide.Player1, new[] { Zigzag }, rules);
        }

        /// <summary>続きの移動の候補のマス</summary>
        private static List<BoardPosition> FollowUpDestinations(Match<Card> match)
        {
            var results = new List<BoardPosition>();
            match.GetFollowUpMoveDestinations(results);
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

        /// <summary>失敗した操作で変わってはいけない値をまとめて取る</summary>
        private (int Cost, int Hand, int Discard, BoardPosition Position, bool Pending) Snapshot(Match<Card> match)
        {
            var player = match.GetPlayer(PlayerSide.Player1);
            return (player.RemainingCost, player.Hand.Count, player.DiscardCount, PositionOf(match, _piece1), match.HasFollowUpMove);
        }

        // ---- 1 回目 ----

        [Test]
        public void 使うと1回目だけ動き_続きの移動を選ぶ途中になる()
        {
            var match = MakeStarted();
            var player = match.GetPlayer(PlayerSide.Player1);
            var cost = player.RemainingCost;

            Assert.That(match.HasFollowUpMove, Is.False);
            Assert.That(match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, _piece1), Is.EqualTo(new BoardPosition(4, 4)));
            Assert.That(match.HasFollowUpMove, Is.True);
            Assert.That(match.FollowUpMoveCard, Is.SameAs(Zigzag));
            Assert.That(player.RemainingCost, Is.EqualTo(cost - Zigzag.Cost));
            // 2 回目の候補は、1 回目のあとの位置から出す
            Assert.That(FollowUpDestinations(match), Is.EquivalentTo(Squares((3, 5), (5, 5))));
        }

        [Test]
        public void 続きの移動の候補は2Pでは盤の下向きが前()
        {
            var match = MakeStarted((0, 0), (3, 4), PlayerSide.Player2, new[] { Zigzag });

            Assert.That(match.TryUseCard(PlayerSide.Player2, Zigzag, new BoardPosition(4, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(FollowUpDestinations(match), Is.EquivalentTo(Squares((3, 2), (5, 2))));
        }

        // ---- 2 回目を選ぶ ----

        [Test]
        public void 千鳥足の2回目の行き先を選ぶとコストを払わずに進み_続きの移動は終わる()
        {
            var match = MakeStarted();
            match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4));
            var cost = match.GetPlayer(PlayerSide.Player1).RemainingCost;

            Assert.That(match.TryFollowUpMove(PlayerSide.Player1, new BoardPosition(5, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, _piece1), Is.EqualTo(new BoardPosition(5, 5)));
            Assert.That(match.HasFollowUpMove, Is.False);
            Assert.That(match.FollowUpMoveCard, Is.Null);
            Assert.That(FollowUpDestinations(match), Is.Empty);
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(cost));
        }

        [Test]
        public void 千鳥足の2回目の候補にないマスは選べず_何も変わらない()
        {
            var match = MakeStarted();
            match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4));
            var before = Snapshot(match);

            Assert.That(match.TryFollowUpMove(PlayerSide.Player1, new BoardPosition(4, 5)), Is.EqualTo(MatchActionResult.CannotMove));
            Assert.That(match.TryFollowUpMove(PlayerSide.Player1, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.CannotMove));

            Assert.That(Snapshot(match), Is.EqualTo(before));
        }

        [Test]
        public void 千鳥足の2回目の行き先も空いていなければ選べない()
        {
            var match = MakeStarted((3, 3), (5, 5), PlayerSide.Player1, new[] { Zigzag });
            match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4));

            Assert.That(FollowUpDestinations(match), Is.EquivalentTo(Squares((3, 5))));
            Assert.That(match.TryFollowUpMove(PlayerSide.Player1, new BoardPosition(5, 5)), Is.EqualTo(MatchActionResult.CannotMove));
        }

        [Test]
        public void 移動開始時の処理が断る2回目の行き先は候補に出ず_選べない()
        {
            var rule = new LogRule { Refuse = new BoardPosition(5, 5) };
            var match = MakeStarted(rule);
            match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4));

            Assert.That(FollowUpDestinations(match), Is.EquivalentTo(Squares((3, 5))));
            Assert.That(match.TryFollowUpMove(PlayerSide.Player1, new BoardPosition(5, 5)), Is.EqualTo(MatchActionResult.CannotMove));
            Assert.That(match.HasFollowUpMove, Is.True);
        }

        // ---- 止める ----

        [Test]
        public void ここで止めると1回で終わる()
        {
            var match = MakeStarted();
            match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4));

            Assert.That(match.StopFollowUpMove(PlayerSide.Player1), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, _piece1), Is.EqualTo(new BoardPosition(4, 4)));
            Assert.That(match.HasFollowUpMove, Is.False);
            Assert.That(match.EndTurn(PlayerSide.Player1), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 千鳥足の2回目の候補がなければ続きの移動にならない()
        {
            var rule = new LogRule();
            // 1 回目の行き先 (4, 4) から見た斜め前 (3, 5) と (5, 5) をふさぐ
            var match = MakeStarted((3, 3), (3, 5), PlayerSide.Player1, new[] { Zigzag }, rule);
            match.Board.Place(new Piece(PieceKind.King, PlayerSide.Player2, Config), new BoardPosition(5, 5));

            Assert.That(match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.HasFollowUpMove, Is.False);
            Assert.That(rule.Log, Is.EqualTo(new[] { "MoveEnd Card (4, 4)", "CardEffectEnd 千鳥足の行軍" }));
        }

        // ---- 途中はほかの操作ができない ----

        [Test]
        public void 続きの移動を選ぶ途中は_ドローも別のカードも通常の移動も手番の終了もできない()
        {
            var ruts = CardCatalog.Get(CardCatalog.RookIronRuts);
            var well = CardCatalog.Get(CardCatalog.CommonVillageWell);
            var match = MakeStarted((3, 3), (7, 7), PlayerSide.Player1, new[] { well, ruts, Zigzag });
            match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4));
            var before = Snapshot(match);

            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.FollowUpMovePending));
            Assert.That(match.TryUseCard(PlayerSide.Player1, well), Is.EqualTo(MatchActionResult.FollowUpMovePending));
            Assert.That(match.TryUseCard(PlayerSide.Player1, ruts, new BoardPosition(4, 5)), Is.EqualTo(MatchActionResult.FollowUpMovePending));
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(4, 5)), Is.EqualTo(MatchActionResult.FollowUpMovePending));
            Assert.That(match.TryMove(PlayerSide.Player1, Direction.Up), Is.EqualTo(MatchActionResult.FollowUpMovePending));
            Assert.That(match.EndTurn(PlayerSide.Player1), Is.EqualTo(MatchActionResult.FollowUpMovePending));

            Assert.That(Snapshot(match), Is.EqualTo(before));
            Assert.That(match.ActivePlayer, Is.EqualTo(PlayerSide.Player1));
        }

        [Test]
        public void 続きの移動を選ぶ途中は_通常の移動とカードの行き先の候補を出さない()
        {
            var ruts = CardCatalog.Get(CardCatalog.RookIronRuts);
            var match = MakeStarted((3, 3), (7, 7), PlayerSide.Player1, new[] { ruts, Zigzag });
            match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4));
            var options = new List<MoveOption>();
            var movable = new List<BoardPosition>();
            var destinations = new List<BoardPosition>();

            match.GetMoveOptions(options);
            match.GetMovablePositions(movable);
            match.GetCardDestinations(ruts, destinations);

            Assert.That(options, Is.Empty);
            Assert.That(movable, Is.Empty);
            Assert.That(destinations, Is.Empty);
        }

        [Test]
        public void 続きの移動を選ぶ途中でなければ_選ぶ操作も止める操作もできない()
        {
            var match = MakeStarted();

            Assert.That(match.TryFollowUpMove(PlayerSide.Player1, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.NoFollowUpMove));
            Assert.That(match.StopFollowUpMove(PlayerSide.Player1), Is.EqualTo(MatchActionResult.NoFollowUpMove));
        }

        [Test]
        public void 手番でない人は続きの移動を選べない()
        {
            var match = MakeStarted();
            match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4));

            Assert.That(match.TryFollowUpMove(PlayerSide.Player2, new BoardPosition(5, 5)), Is.EqualTo(MatchActionResult.NotYourTurn));
            Assert.That(match.StopFollowUpMove(PlayerSide.Player2), Is.EqualTo(MatchActionResult.NotYourTurn));
            Assert.That(match.HasFollowUpMove, Is.True);
        }

        // ---- 数え方とタイミング ----

        [Test]
        public void 千鳥足の2回とも移動として数える()
        {
            var match = MakeStarted();
            match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4));
            match.TryFollowUpMove(PlayerSide.Player1, new BoardPosition(3, 5));

            Assert.That(match.GetPlayer(PlayerSide.Player1).MovesThisTurn, Is.EqualTo(2));
        }

        [Test]
        public void カード効果適用終了時は2回目の移動のあとに呼ぶ()
        {
            var rule = new LogRule();
            var match = MakeStarted(rule);

            match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4));
            Assert.That(rule.Log, Is.EqualTo(new[] { "MoveEnd Card (4, 4)" }));

            match.TryFollowUpMove(PlayerSide.Player1, new BoardPosition(5, 5));
            Assert.That(rule.Log, Is.EqualTo(new[] { "MoveEnd Card (4, 4)", "MoveEnd Card (5, 5)", "CardEffectEnd 千鳥足の行軍" }));
        }

        [Test]
        public void カード効果適用終了時は止めたときに呼ぶ()
        {
            var rule = new LogRule();
            var match = MakeStarted(rule);

            match.TryUseCard(PlayerSide.Player1, Zigzag, new BoardPosition(4, 4));
            match.StopFollowUpMove(PlayerSide.Player1);

            Assert.That(rule.Log, Is.EqualTo(new[] { "MoveEnd Card (4, 4)", "CardEffectEnd 千鳥足の行軍" }));
        }
    }
}
