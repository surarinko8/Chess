using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>手札からカードを選んで使う操作の状態 (<see cref="CardUseController"/>) のテスト (Issue #26)</summary>
    public class CardUseControllerTests
    {
        /// <summary>シャッフルしても並びを変えない乱数 (Fisher-Yates で毎回 j = i になる) 山札の並びどおりに配るため</summary>
        private sealed class NoShuffleRandom : Random
        {
            /// <summary>いつも最後の添え字を返す</summary>
            public override int Next(int maxValue) => maxValue - 1;
        }

        /// <summary>転がる丸太 (攻撃、コスト 2、自分の駒の前方 2 マス目の横一列)</summary>
        private static Card Logs => CardCatalog.Get(CardCatalog.CommonLogs);

        /// <summary>村の井戸 (回復 2、コスト 1)</summary>
        private static Card Well => CardCatalog.Get(CardCatalog.CommonVillageWell);

        /// <summary>渡し舟 (移動補助、行き先を選ぶ)</summary>
        private static Card Ferry => CardCatalog.Get(CardCatalog.CommonFerry);

        /// <summary>千鳥足の行軍 (ポーンの移動補助、斜め前に 2 回動く 2 回目は選ぶか止める)</summary>
        private static Card Zigzag => CardCatalog.Get(CardCatalog.PawnZigzagMarch);

        /// <summary>入れ替えの仮面 (移動補助、行き先を選ばない、コスト 4)</summary>
        private static Card Masks => CardCatalog.Get(CardCatalog.QueenMasks);

        /// <summary>手札を埋めるカード (公平の天秤)</summary>
        private static Card Filler => CardCatalog.Get(CardCatalog.CommonBalanceScale);

        /// <summary>1P の駒</summary>
        private Piece mine;

        /// <summary>
        /// 1P (キング) を (3, 3)、2P (キング) を (3, 6) に置き、1P が先攻の試合を始める
        /// 山札はシャッフルせず上 (末尾) から配るので、1P の最初の手札 3 枚は cards になる
        /// </summary>
        /// <param name="cost">毎手番のコスト</param>
        /// <param name="cards">1P の手札にするカード 3 枚</param>
        private Match<Card> MakeStarted(int cost, params Card[] cards)
        {
            return MakeStartedWith(PieceKind.King, new BoardPosition(3, 3), cost, cards);
        }

        /// <summary>
        /// 1P の駒の種類と位置を指定して、2P (キング) を (3, 6) に置き、1P が先攻の試合を始める
        /// </summary>
        /// <param name="kind">1P の駒の種類</param>
        /// <param name="position">1P の駒の位置</param>
        /// <param name="cost">毎手番のコスト</param>
        /// <param name="cards">1P の手札にするカード 3 枚</param>
        private Match<Card> MakeStartedWith(PieceKind kind, BoardPosition position, int cost, params Card[] cards)
        {
            GameConfig config = GameConfig.Standard;
            var board = new GameBoard(config);
            mine = new Piece(kind, PlayerSide.Player1, config);
            var enemy = new Piece(PieceKind.King, PlayerSide.Player2, config);
            board.Place(mine, position);
            board.Place(enemy, new BoardPosition(3, 6));
            var match = new Match<Card>(config, board, mine, enemy,
                new DeckPile<Card>(Enumerable.Repeat(Filler, 10).Concat(cards), new NoShuffleRandom()),
                new DeckPile<Card>(Enumerable.Repeat(Filler, 10), new NoShuffleRandom()),
                new FixedCostSupply(cost), PlayerSide.Player1);
            match.Start();
            return match;
        }

        /// <summary>1P の手札の中で、カードが何枚目にあるか</summary>
        private static int IndexOf(Match<Card> match, Card card)
        {
            IReadOnlyList<Card> hand = match.GetPlayer(PlayerSide.Player1).Hand;
            for (int i = 0; i < hand.Count; i++)
            {
                if (ReferenceEquals(hand[i], card)) return i;
            }
            throw new InvalidOperationException("手札にない: " + card);
        }

        /// <summary>
        /// 行き先を選ぶカードを選び、使用して行き先を選ぶ段階に入る (使うことと行き先を選ぶことは別の段階、docs/decisions/0035)
        /// </summary>
        private static void Enter(CardUseController controller, Match<Card> match, Card card)
        {
            controller.Toggle(IndexOf(match, card));
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.ChoosingDestination));
        }

        [Test]
        public void 選ぶ_攻撃カードは自分の駒から見た範囲が出る()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            Assert.That(controller.Toggle(IndexOf(match, Logs)), Is.EqualTo(CardUseStep.Selected));
            Assert.That(controller.SelectedCard, Is.SameAs(Logs));
            // 1P の前方は行が増える向きなので、(3, 3) の前方 2 マス目は 5 行目
            Assert.That(controller.RangePositions, Is.EquivalentTo(Enumerable.Range(0, 8).Select(x => new BoardPosition(x, 5))));
        }

        [Test]
        public void 選ぶ_攻撃でないカードは範囲を出さない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Logs));
            controller.Toggle(IndexOf(match, Well));
            Assert.That(controller.SelectedCard, Is.SameAs(Well));
            Assert.That(controller.RangePositions, Is.Empty);
        }

        [Test]
        public void 選ぶ_同じカードをもう一度選ぶと選びを解く()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Logs));
            Assert.That(controller.Toggle(IndexOf(match, Logs)), Is.EqualTo(CardUseStep.Cancelled));
            Assert.That(controller.HasSelection, Is.False);
            Assert.That(controller.RangePositions, Is.Empty);
        }

        [Test]
        public void 選ぶ_ドラッグで持ち上げたときは選んだままにする()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Select(IndexOf(match, Logs));
            Assert.That(controller.Select(IndexOf(match, Logs)), Is.EqualTo(CardUseStep.Selected));
            Assert.That(controller.SelectedCard, Is.SameAs(Logs));
        }

        [Test]
        public void 選ぶ_手札の範囲の外は無視する()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            Assert.That(controller.Toggle(3), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.Toggle(-1), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.HasSelection, Is.False);
        }

        [Test]
        public void 使う_使うとCoreのカードの使用が呼ばれ手札とコストが減る()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Logs));
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.Used));
            PlayerState<Card> player = match.GetPlayer(PlayerSide.Player1);
            Assert.That(player.Hand, Does.Not.Contain(Logs));
            Assert.That(player.RemainingCost, Is.EqualTo(8));
            Assert.That(controller.HasSelection, Is.False);
            Assert.That(controller.RangePositions, Is.Empty);
        }

        [Test]
        public void 使う_選んでいなければ何もしない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            Assert.That(new CardUseController(match).RequestUse(), Is.EqualTo(CardUseStep.Ignored));
        }

        [Test]
        public void 確認_満タンの駒への回復は確認を求め使わずに待つ()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Well));
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.NeedsConfirmation));
            Assert.That(controller.IsConfirming, Is.True);
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand, Does.Contain(Well));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(10));
        }

        [Test]
        public void 確認_はいで使う()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Well));
            controller.RequestUse();
            Assert.That(controller.Confirm(), Is.EqualTo(CardUseStep.Used));
            Assert.That(controller.IsConfirming, Is.False);
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand, Does.Not.Contain(Well));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(9));
        }

        [Test]
        public void 確認_いいえなら使わずにカードは選んだまま()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Well));
            controller.RequestUse();
            Assert.That(controller.Decline(), Is.EqualTo(CardUseStep.Selected));
            Assert.That(controller.IsConfirming, Is.False);
            Assert.That(controller.SelectedCard, Is.SameAs(Well));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand, Does.Contain(Well));
        }

        [Test]
        public void 確認_確認の途中はほかのカードを選べない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Well));
            controller.RequestUse();
            Assert.That(controller.Toggle(IndexOf(match, Logs)), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.SelectedCard, Is.SameAs(Well));
        }

        [Test]
        public void 確認_体力が減っていれば確認せずに使う()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            mine.Health.Damage(3);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Well));
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.Used));
            Assert.That(mine.Health.Current, Is.EqualTo(mine.Health.Max - 1));
        }

        [Test]
        public void 確認_確認の途中でなければはいもいいえも無視する()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            Assert.That(controller.Confirm(), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.Decline(), Is.EqualTo(CardUseStep.Ignored));
        }

        [Test]
        public void 使えるか_使えるカードは使える()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            Assert.That(new CardUseController(match).GetUsability(IndexOf(match, Logs)), Is.EqualTo(CardUsability.Usable));
        }

        [Test]
        public void 使えるか_コストが足りないカードはコスト不足で使うと断られる()
        {
            Match<Card> match = MakeStarted(1, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            Assert.That(controller.GetUsability(IndexOf(match, Logs)), Is.EqualTo(CardUsability.NotEnoughCost));
            controller.Toggle(IndexOf(match, Logs));
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.Refused));
            Assert.That(controller.LastRefusal, Is.EqualTo(CardUsability.NotEnoughCost));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand, Does.Contain(Logs));
        }

        [Test]
        public void 使えるか_行き先を選ぶ移動補助カードは候補があれば使える()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            Assert.That(controller.GetUsability(IndexOf(match, Ferry)), Is.EqualTo(CardUsability.Usable));
        }

        [Test]
        public void 使えるか_候補のない移動補助カードは使えない()
        {
            // ポーンが最後の行にいると、斜め前の行き先がない
            Match<Card> match = MakeStartedWith(PieceKind.Pawn, new BoardPosition(2, 7), 10, Logs, Well, Zigzag);
            var controller = new CardUseController(match);
            Assert.That(controller.GetUsability(IndexOf(match, Zigzag)), Is.EqualTo(CardUsability.CannotApply));
            controller.Toggle(IndexOf(match, Zigzag));
            Assert.That(controller.DestinationPositions, Is.Empty);
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.Refused));
        }

        [Test]
        public void 行き先の段階_使用すると候補のマスを出す()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            Enter(controller, match, Ferry);
            var expected = new List<BoardPosition>();
            match.GetCardDestinations(Ferry, expected);
            Assert.That(expected, Is.Not.Empty);
            Assert.That(controller.DestinationPositions, Is.EquivalentTo(expected));
            // 渡し舟は縦横に 2 マスまで 駒のいるマスや斜めは含まない
            Assert.That(controller.DestinationPositions, Does.Contain(new BoardPosition(3, 5)));
            Assert.That(controller.DestinationPositions, Does.Not.Contain(new BoardPosition(4, 4)));
            Assert.That(controller.RangePositions, Is.Empty);
        }

        [Test]
        public void 選ぶ_行き先を選ばないカードや選び直しでは候補を出さない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Ferry));
            controller.Toggle(IndexOf(match, Well));
            Assert.That(controller.DestinationPositions, Is.Empty);
            controller.Toggle(IndexOf(match, Ferry));
            controller.Cancel();
            Assert.That(controller.DestinationPositions, Is.Empty);
        }

        [Test]
        public void 選ぶ_行き先を選ぶカードは選んだだけでは候補を出さず段階にも入らない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Ferry));
            Assert.That(controller.DestinationPositions, Is.Empty);
            Assert.That(controller.Phase, Is.EqualTo(CardUsePhase.Selecting));
        }

        [Test]
        public void 使う_行き先を選ぶカードは使用すると行き先を選ぶ段階に入りまだ使わない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            int costBefore = match.GetPlayer(PlayerSide.Player1).RemainingCost;
            Enter(controller, match, Ferry);
            Assert.That(controller.Phase, Is.EqualTo(CardUsePhase.ChoosingDestination));
            Assert.That(controller.IsChoosingDestination, Is.True);
            Assert.That(controller.HasSelection, Is.True);
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand, Does.Contain(Ferry));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(costBefore));
        }

        [Test]
        public void 段階_行き先を選ぶ間はほかのカードを選べず使用も受け付けない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            Enter(controller, match, Ferry);
            Assert.That(controller.Toggle(IndexOf(match, Well)), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.Select(IndexOf(match, Well)), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.SelectedCard, Is.SameAs(Ferry));
        }

        [Test]
        public void 段階_戻ると手札に戻り何も使わず候補も消える()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            int costBefore = match.GetPlayer(PlayerSide.Player1).RemainingCost;
            Enter(controller, match, Ferry);
            Assert.That(controller.BackToSelecting(), Is.EqualTo(CardUseStep.Selected));
            Assert.That(controller.Phase, Is.EqualTo(CardUsePhase.Selecting));
            Assert.That(controller.DestinationPositions, Is.Empty);
            Assert.That(controller.SelectedCard, Is.SameAs(Ferry));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand, Does.Contain(Ferry));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(costBefore));
            // 選んだままなので、もう一度使用すれば段階に入れる
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.ChoosingDestination));
        }

        [Test]
        public void 段階_行き先を選ぶ段階でなければ戻っても何もしない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Ferry));
            Assert.That(controller.BackToSelecting(), Is.EqualTo(CardUseStep.Ignored));
        }

        [Test]
        public void 段階_選びを全部解くと段階も抜ける()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            Enter(controller, match, Ferry);
            controller.Cancel();
            Assert.That(controller.Phase, Is.EqualTo(CardUsePhase.Selecting));
            Assert.That(controller.HasSelection, Is.False);
        }

        [Test]
        public void 行き先_候補のマスを選ぶとそこへ使い選びを解く()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            Enter(controller, match, Ferry);
            int costBefore = match.GetPlayer(PlayerSide.Player1).RemainingCost;
            Assert.That(controller.IsDestination(new BoardPosition(3, 5)), Is.True);
            Assert.That(controller.SelectDestination(new BoardPosition(3, 5)), Is.EqualTo(CardUseStep.Used));
            Assert.That(match.Board.TryGetPosition(mine, out BoardPosition position), Is.True);
            Assert.That(position, Is.EqualTo(new BoardPosition(3, 5)));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand, Does.Not.Contain(Ferry));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(costBefore - Ferry.Cost));
            Assert.That(controller.HasSelection, Is.False);
            Assert.That(controller.DestinationPositions, Is.Empty);
        }

        [Test]
        public void 行き先_候補でないマスは何もせず選びも変えない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            Enter(controller, match, Ferry);
            Assert.That(controller.IsDestination(new BoardPosition(4, 4)), Is.False);
            Assert.That(controller.SelectDestination(new BoardPosition(4, 4)), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.SelectedCard, Is.SameAs(Ferry));
            Assert.That(controller.DestinationPositions, Is.Not.Empty);
        }

        [Test]
        public void 行き先_カードを選んでいないときは何もしない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            Assert.That(controller.IsDestination(new BoardPosition(3, 5)), Is.False);
            Assert.That(controller.SelectDestination(new BoardPosition(3, 5)), Is.EqualTo(CardUseStep.Ignored));
        }

        [Test]
        public void 行き先_行き先を選ばないカードの選び中は候補がなく何もしない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Well));
            Assert.That(controller.SelectDestination(new BoardPosition(3, 5)), Is.EqualTo(CardUseStep.Ignored));
        }

        [Test]
        public void 行き先_コストが足りなければ段階に入れず理由を残す()
        {
            Match<Card> match = MakeStarted(0, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Ferry));
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.Refused));
            Assert.That(controller.LastRefusal, Is.EqualTo(CardUsability.NotEnoughCost));
            Assert.That(controller.Phase, Is.EqualTo(CardUsePhase.Selecting));
        }

        [Test]
        public void 続き_千鳥足の行軍は1回目のあと2回目の候補を出して途中になる()
        {
            Match<Card> match = MakeStartedWith(PieceKind.Pawn, new BoardPosition(3, 3), 10, Logs, Well, Zigzag);
            var controller = new CardUseController(match);
            Enter(controller, match, Zigzag);
            Assert.That(controller.DestinationPositions, Is.EquivalentTo(new[] { new BoardPosition(2, 4), new BoardPosition(4, 4) }));
            Assert.That(controller.SelectDestination(new BoardPosition(2, 4)), Is.EqualTo(CardUseStep.FollowUpPending));
            Assert.That(controller.IsFollowingUp, Is.True);
            Assert.That(controller.HasSelection, Is.False);
            // 2 回目の候補は、1 回目のあとの位置 (2, 4) から出す
            Assert.That(controller.DestinationPositions, Is.EquivalentTo(new[] { new BoardPosition(1, 5), new BoardPosition(3, 5) }));
        }

        [Test]
        public void 続き_途中はほかの操作を受け付けず手札はどれも使えない()
        {
            Match<Card> match = MakeStartedWith(PieceKind.Pawn, new BoardPosition(3, 3), 10, Logs, Well, Zigzag);
            var controller = new CardUseController(match);
            Enter(controller, match, Zigzag);
            controller.SelectDestination(new BoardPosition(2, 4));
            for (int i = 0; i < match.GetPlayer(PlayerSide.Player1).Hand.Count; i++)
            {
                Assert.That(controller.GetUsability(i), Is.EqualTo(CardUsability.Unavailable));
            }
            Assert.That(controller.Toggle(0), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.Select(0), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.HasSelection, Is.False);
            // 選びを解く操作で、続きの候補を失わない
            controller.Cancel();
            Assert.That(controller.DestinationPositions, Is.Not.Empty);
        }

        [Test]
        public void 続き_2回目の候補を選ぶと動いて途中を終える()
        {
            Match<Card> match = MakeStartedWith(PieceKind.Pawn, new BoardPosition(3, 3), 10, Logs, Well, Zigzag);
            var controller = new CardUseController(match);
            Enter(controller, match, Zigzag);
            controller.SelectDestination(new BoardPosition(2, 4));
            Assert.That(controller.IsDestination(new BoardPosition(3, 5)), Is.True);
            Assert.That(controller.IsDestination(new BoardPosition(4, 4)), Is.False);
            Assert.That(controller.SelectDestination(new BoardPosition(4, 4)), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.IsFollowingUp, Is.True);
            Assert.That(controller.SelectDestination(new BoardPosition(3, 5)), Is.EqualTo(CardUseStep.Used));
            Assert.That(controller.IsFollowingUp, Is.False);
            Assert.That(controller.DestinationPositions, Is.Empty);
            Assert.That(match.Board.TryGetPosition(mine, out BoardPosition position), Is.True);
            Assert.That(position, Is.EqualTo(new BoardPosition(3, 5)));
        }

        [Test]
        public void 続き_ここで止めると1回目の位置のまま途中を終える()
        {
            Match<Card> match = MakeStartedWith(PieceKind.Pawn, new BoardPosition(3, 3), 10, Logs, Well, Zigzag);
            var controller = new CardUseController(match);
            Enter(controller, match, Zigzag);
            controller.SelectDestination(new BoardPosition(2, 4));
            Assert.That(controller.StopFollowUp(), Is.EqualTo(CardUseStep.Used));
            Assert.That(controller.IsFollowingUp, Is.False);
            Assert.That(controller.DestinationPositions, Is.Empty);
            Assert.That(match.Board.TryGetPosition(mine, out BoardPosition position), Is.True);
            Assert.That(position, Is.EqualTo(new BoardPosition(2, 4)));
            // 終えたあとは手札がまた使える
            Assert.That(controller.GetUsability(IndexOf(match, Well)), Is.EqualTo(CardUsability.Usable));
        }

        [Test]
        public void 続き_途中でなければ止めても何もしない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            Assert.That(controller.StopFollowUp(), Is.EqualTo(CardUseStep.Ignored));
        }

        [Test]
        public void 続き_1回目のあとに2回目の候補がなければ途中にならない()
        {
            // (4, 6) のポーンは 1 回目で最後の行に着き、2 回目の行き先がない
            Match<Card> match = MakeStartedWith(PieceKind.Pawn, new BoardPosition(4, 6), 10, Logs, Well, Zigzag);
            var controller = new CardUseController(match);
            Enter(controller, match, Zigzag);
            Assert.That(controller.SelectDestination(new BoardPosition(5, 7)), Is.EqualTo(CardUseStep.Used));
            Assert.That(controller.IsFollowingUp, Is.False);
        }

        [Test]
        public void 使えるか_行き先を選ばない入れ替えの仮面は使える()
        {
            Match<Card> match = MakeStarted(10, Masks, Well, Ferry);
            var controller = new CardUseController(match);
            Assert.That(controller.GetUsability(IndexOf(match, Masks)), Is.EqualTo(CardUsability.Usable));
            controller.Toggle(IndexOf(match, Masks));
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.Used));
            Assert.That(match.Board.TryGetPosition(mine, out BoardPosition position), Is.True);
            Assert.That(position, Is.EqualTo(new BoardPosition(3, 6)));
        }

        [Test]
        public void 使えるか_効果を与えられないカードは使えない()
        {
            // 狼煙台は 1 回の手番に 1 枚だけ 1 枚目を使ったあとの 2 枚目は使えない
            Card beacon = CardCatalog.Get(CardCatalog.RookBeacon);
            Match<Card> match = MakeStarted(10, beacon, beacon, Well);
            Assert.That(match.TryUseCard(PlayerSide.Player1, beacon), Is.EqualTo(MatchActionResult.Success));
            Assert.That(new CardUseController(match).GetUsability(IndexOf(match, beacon)), Is.EqualTo(CardUsability.CannotApply));
        }

        [Test]
        public void 使えるか_手札の範囲の外は例外()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            Assert.Throws<ArgumentOutOfRangeException>(() => new CardUseController(match).GetUsability(3));
        }

        [Test]
        public void 手番_手番が替わったら前の選びでは使えず選びを解く()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Logs));
            match.EndTurn(PlayerSide.Player1);
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.HasSelection, Is.False);
        }

        [Test]
        public void 手札_同じ手番のまま手札が変わったら古い選びでは使わず選びを解く()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Logs));
            // 選んだあとに別の経路で村の井戸を使うと、手札が詰まって選んだ添え字にカードがなくなる
            Assert.That(match.TryUseCard(PlayerSide.Player1, Well), Is.EqualTo(MatchActionResult.Success));
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.HasSelection, Is.False);
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand, Does.Contain(Logs));
        }

        [Test]
        public void 確認_確認の途中で選びが古くなったらはいでも使わない()
        {
            Match<Card> match = MakeStarted(10, Well, Logs, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Well));
            Assert.That(controller.RequestUse(), Is.EqualTo(CardUseStep.NeedsConfirmation));
            // 確認の途中に転がる丸太が使われると、手札が詰まって選んだ添え字に村の井戸がなくなる
            Assert.That(match.TryUseCard(PlayerSide.Player1, Logs), Is.EqualTo(MatchActionResult.Success));
            Assert.That(controller.Confirm(), Is.EqualTo(CardUseStep.Ignored));
            Assert.That(controller.HasSelection, Is.False);
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand, Does.Contain(Well));
        }

        [Test]
        public void 手番_試合が終わったら使えない()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            match.GetPlayer(PlayerSide.Player2).Piece.Health.Damage(100);
            Assert.That(controller.GetUsability(IndexOf(match, Logs)), Is.EqualTo(CardUsability.Unavailable));
        }

        [Test]
        public void 取り消す_選びと確認の途中を解く()
        {
            Match<Card> match = MakeStarted(10, Logs, Well, Ferry);
            var controller = new CardUseController(match);
            controller.Toggle(IndexOf(match, Well));
            controller.RequestUse();
            controller.Cancel();
            Assert.That(controller.HasSelection, Is.False);
            Assert.That(controller.IsConfirming, Is.False);
        }

        [Test]
        public void 作る_試合がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => new CardUseController(null));
        }
    }
}
