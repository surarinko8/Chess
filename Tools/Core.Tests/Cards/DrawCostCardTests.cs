using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Timings;
using NUnit.Framework;
using static Chess.Core.Tests.Cards.LastingEffectMatches;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// カタログに入れた、ドロー・手札・コストに関わるカード (仕様書「カード一覧」) の値と効果のテスト (#136)
    /// 流れ着いた瓶・狼煙・槍の隊列・借り物の時間・王の関所
    /// </summary>
    public class DrawCostCardTests
    {
        /// <summary>カタログのカード</summary>
        private static Card Get(string id) => CardCatalog.Get(id);

        /// <summary>流れ着いた瓶 (2 枚引く)</summary>
        private static Card Bottles => Get(CardCatalog.CommonBottles);

        /// <summary>狼煙 (次の自分の手番の始めに 2 枚引く)</summary>
        private static Card SignalFire => Get(CardCatalog.CommonSignalFire);

        /// <summary>槍の隊列 (1 枚引く、この手番に斜め前に 1 マス動いていればもう 1 枚)</summary>
        private static Card SpearWall => Get(CardCatalog.PawnSpearWall);

        /// <summary>借り物の時間 (この手番 +2、次の自分の手番 -3)</summary>
        private static Card BorrowedTime => Get(CardCatalog.CommonBorrowedTime);

        /// <summary>王の関所 (相手の次の手番 -2、自分の次の手番 +2、1 回の手番に 1 枚だけ)</summary>
        private static Card TollGate => Get(CardCatalog.KingTollGate);

        /// <summary>宝物庫の扉 (次の自分の手番 +2)</summary>
        private static Card Treasury => Get(CardCatalog.KingTreasury);

        /// <summary>行軍の太鼓 (斜め前の左か右へ 1 マス進み、1 枚引く)</summary>
        private static Card WarDrum => Get(CardCatalog.PawnWarDrum);

        /// <summary>
        /// 1 ターンに使えるコストを決めて、1P (kind1) を (3, 1)、2P (キング) を (0, 7) に置いた試合を始める
        /// 山札の並びと配り方は <see cref="LastingEffectMatches.Start"/> と同じ (1P は deck1 の末尾 3 枚を最初に引く)
        /// コストが 0 で止まることを確かめるため、1 ターンのコストを小さくしたいときに使う
        /// </summary>
        private static Match<Card> StartWithCost(int turnCost, PieceKind kind1, IEnumerable<Card> deck1)
        {
            var config = LastingEffectMatches.Config;
            var board = new GameBoard(config);
            var piece1 = new Piece(kind1, PlayerSide.Player1, config);
            var piece2 = new Piece(PieceKind.King, PlayerSide.Player2, config);
            board.Place(piece1, new BoardPosition(3, 1));
            board.Place(piece2, new BoardPosition(0, 7));
            var match = new Match<Card>(config, board, piece1, piece2,
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10).Concat(deck1), new CardEffectTests.NoShuffleRandom()),
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10), new CardEffectTests.NoShuffleRandom()),
                new Chess.Core.Turns.FixedCostSupply(turnCost), PlayerSide.Player1);
            match.Start();
            return match;
        }

        /// <summary>ドロー時に渡された種類を記録する処理</summary>
        private sealed class DrawKindLog : TimingRule
        {
            /// <summary>記録したドローの種類</summary>
            public readonly List<DrawKind> Kinds = new List<DrawKind>();

            /// <summary>種類を記録する</summary>
            public override void OnDraw(DrawArgs args)
            {
                Kinds.Add(args.Kind);
            }
        }

        // ---- 値 ----

        [TestCase(CardCatalog.CommonBottles, "流れ着いた瓶", CardKind.Special, 2, DeckType.Common)]
        [TestCase(CardCatalog.CommonSignalFire, "狼煙", CardKind.Special, 2, DeckType.Common)]
        [TestCase(CardCatalog.PawnSpearWall, "槍の隊列", CardKind.Special, 1, DeckType.Pawn)]
        [TestCase(CardCatalog.CommonBorrowedTime, "借り物の時間", CardKind.Special, 0, DeckType.Common)]
        [TestCase(CardCatalog.KingTollGate, "王の関所", CardKind.Special, 5, DeckType.King)]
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

        [TestCase(LastingEffectKind.NextTurnCostPenalty, true, true)]
        [TestCase(LastingEffectKind.NextTurnDraw, false, true)]
        public void 次の手番のコストを減らす効果は不利で_次の手番に引く効果は有利で_どちらも重ねがけできる(LastingEffectKind kind, bool debuff, bool stackable)
        {
            // 借り物の時間の「次の自分の手番のコスト -3」は自分にかける不利な効果 (docs/decisions/0030) 基本は重ねがけできる (ユーザーの判断、#110)
            Assert.That(LastingEffects.IsDebuff(kind), Is.EqualTo(debuff));
            Assert.That(LastingEffects.IsStackable(kind), Is.EqualTo(stackable));
        }

        [Test]
        public void 手番のコストから負の量は引けない()
        {
            var cost = new Chess.Core.Turns.TurnCost(new Chess.Core.Turns.FixedCostSupply(3));
            cost.StartTurn(1);

            Assert.Throws<System.ArgumentOutOfRangeException>(() => cost.Reduce(-1));
            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        // ---- 流れ着いた瓶 ----

        [Test]
        public void 流れ着いた瓶は2枚引き_ドローのコストを払わず回数にも数えない()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { Bottles }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, Bottles), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.HandCount, Is.EqualTo(3 - 1 + 2));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 2));
            // 効果で引いた後の手番のドローも、1 枚目は 1 コスト (仕様書「デッキと手札」)
            Assert.That(player.NextDrawCost, Is.EqualTo(1));
        }

        [Test]
        public void 流れ着いた瓶は手札の上限までしか引かない()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { Bottles }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryDraw(PlayerSide.Player1);
            match.TryDraw(PlayerSide.Player1);
            Assert.That(player.HandCount, Is.EqualTo(5));

            // 払って捨て札に置いてから引くので、4 枚になって 1 枚だけ引ける (仕様書「カードの種類」)
            Assert.That(match.TryUseCard(PlayerSide.Player1, Bottles), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.HandCount, Is.EqualTo(5));
        }

        // ---- 狼煙 ----

        [Test]
        public void 狼煙は使った手番には引かず_次の自分の手番の始めに2枚引く()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { SignalFire }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, SignalFire), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.HandCount, Is.EqualTo(2));
            match.EndTurn(PlayerSide.Player1);
            Assert.That(player.HandCount, Is.EqualTo(2));

            match.EndTurn(PlayerSide.Player2);

            Assert.That(player.HandCount, Is.EqualTo(4));
            // 効果で引くので、コストを払わず手番のドローの回数にも数えない
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost));
            Assert.That(player.NextDrawCost, Is.EqualTo(1));
        }

        [Test]
        public void 狼煙の分は次の手番の始めの欄として一覧に出て_引いたら消える()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { SignalFire }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, SignalFire);

            Assert.That(player.LastingEffects.NextTurnDraw, Is.EqualTo(2));
            Assert.That(Active(player), Is.EqualTo(new[] { new LastingEffect(LastingEffectKind.NextTurnDraw, 2, LastingEffectExpiry.OwnTurnStart) }));

            SkipRound(match);

            Assert.That(player.LastingEffects.NextTurnDraw, Is.EqualTo(0));
            Assert.That(Active(player), Is.Empty);
        }

        [Test]
        public void 狼煙を2枚使うと重なって次の手番の始めに4枚引く()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { SignalFire, SignalFire }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, SignalFire);
            match.TryUseCard(PlayerSide.Player1, SignalFire);
            Assert.That(player.HandCount, Is.EqualTo(1));

            SkipRound(match);

            Assert.That(player.HandCount, Is.EqualTo(5));
        }

        [Test]
        public void 狼煙は手札が上限なら次の手番の始めに引かず_引けなかった分は残らない()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { SignalFire }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, SignalFire);
            match.TryDraw(PlayerSide.Player1);
            match.TryDraw(PlayerSide.Player1);
            match.TryDraw(PlayerSide.Player1);
            Assert.That(player.HandCount, Is.EqualTo(5));

            SkipRound(match);

            Assert.That(player.HandCount, Is.EqualTo(5));
            Assert.That(player.LastingEffects.NextTurnDraw, Is.EqualTo(0));
        }

        [Test]
        public void 狼煙で引くときは効果で引くドローとしてドロー時を通る()
        {
            // 効果で引くときもドロー時を 1 枚ごとに通る (ユーザーの判断、docs/decisions/0025)
            var log = new DrawKindLog();
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { SignalFire }, new Card[0], rules: new[] { log });
            match.TryUseCard(PlayerSide.Player1, SignalFire);
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);

            Assert.That(log.Kinds, Is.EqualTo(new[] { DrawKind.Effect, DrawKind.Effect }));
        }

        // ---- 槍の隊列 ----

        [Test]
        public void 槍の隊列はこの手番に斜め前に動いていなければ1枚引く()
        {
            var match = Start(PieceKind.Pawn, (3, 1), PieceKind.King, (0, 7), new[] { SpearWall }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, SpearWall), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.HandCount, Is.EqualTo(3 - 1 + 1));
        }

        [Test]
        public void 槍の隊列はこの手番に斜め前に1マス動いていればもう1枚引く()
        {
            var match = Start(PieceKind.Pawn, (3, 1), PieceKind.King, (0, 7), new[] { SpearWall, WarDrum }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            // 行軍の太鼓で斜め前に動き、1 枚引く (手札 3 → 2 → 3)
            Assert.That(match.TryUseCard(PlayerSide.Player1, WarDrum, new BoardPosition(4, 2)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.ForwardDiagonalStepsThisTurn, Is.EqualTo(1));

            Assert.That(match.TryUseCard(PlayerSide.Player1, SpearWall), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.HandCount, Is.EqualTo(3 - 1 + 2));
        }

        [Test]
        public void 槍の隊列は前の手番に斜め前に動いた分を数えない()
        {
            var match = Start(PieceKind.Pawn, (3, 1), PieceKind.King, (0, 7), new[] { SpearWall, WarDrum }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, WarDrum, new BoardPosition(4, 2));
            SkipRound(match);
            Assert.That(player.ForwardDiagonalStepsThisTurn, Is.EqualTo(0));
            // 試合のあいだの回数 (行軍の刻み目) は残る
            Assert.That(player.ForwardDiagonalSteps, Is.EqualTo(1));
            var before = player.HandCount;

            match.TryUseCard(PlayerSide.Player1, SpearWall);

            Assert.That(player.HandCount, Is.EqualTo(before - 1 + 1));
        }

        [Test]
        public void 槍の隊列はポーンの通常の移動で前に動いただけなら1枚引く()
        {
            var match = Start(PieceKind.Pawn, (3, 1), PieceKind.King, (0, 7), new[] { SpearWall }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 2)), Is.EqualTo(MatchActionResult.Success));

            match.TryUseCard(PlayerSide.Player1, SpearWall);

            Assert.That(player.HandCount, Is.EqualTo(3 - 1 + 1));
        }

        [Test]
        public void 槍の隊列は2枚目を手札の上限までしか引かない()
        {
            var match = Start(PieceKind.Pawn, (3, 1), PieceKind.King, (0, 7), new[] { SpearWall, WarDrum }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, WarDrum, new BoardPosition(4, 2));
            match.TryDraw(PlayerSide.Player1);
            match.TryDraw(PlayerSide.Player1);
            Assert.That(player.HandCount, Is.EqualTo(5));

            match.TryUseCard(PlayerSide.Player1, SpearWall);

            Assert.That(player.HandCount, Is.EqualTo(5));
        }

        // ---- 借り物の時間 ----

        [Test]
        public void 借り物の時間はこの手番に使えるコストを2増やし_次の自分の手番に3減らす()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { BorrowedTime }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, BorrowedTime), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost + 2));
            Assert.That(Active(player), Is.EqualTo(new[] { new LastingEffect(LastingEffectKind.NextTurnCostPenalty, 3, LastingEffectExpiry.OwnTurnStart) }));
            Assert.That(player.LastingEffects.HasDebuffs, Is.True);

            SkipRound(match);
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 3));
            Assert.That(Active(player), Is.Empty);

            SkipRound(match);
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost));
        }

        [Test]
        public void 借り物の時間の次の手番のコストは0より下にならない()
        {
            // ダメージやコストを増減する効果は、0 より下にはしない (仕様書「カードの効果が働くタイミング」)
            var match = StartWithCost(2, PieceKind.King, new[] { BorrowedTime });
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, BorrowedTime);

            SkipRound(match);
            Assert.That(player.RemainingCost, Is.EqualTo(0));

            SkipRound(match);
            Assert.That(player.RemainingCost, Is.EqualTo(2));
        }

        [Test]
        public void 借り物の時間を2枚使うと重なって次の手番に6減る()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { BorrowedTime, BorrowedTime }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, BorrowedTime);
            match.TryUseCard(PlayerSide.Player1, BorrowedTime);
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost + 4));

            SkipRound(match);

            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 6));
        }

        [Test]
        public void 借り物の時間の次の手番の分は清めの香炉で消える()
        {
            var censer = Get(CardCatalog.BishopCenser);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { censer, BorrowedTime }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, BorrowedTime);

            match.TryUseCard(PlayerSide.Player1, censer);
            Assert.That(player.LastingEffects.NextTurnCostPenalty, Is.EqualTo(0));

            SkipRound(match);
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost));
        }

        [Test]
        public void 借り物の時間と宝物庫の扉が重なると足し引きしてから0で止める()
        {
            // 量は途中で切らず、全部終わってから 0 で切る (docs/decisions/0025 の 2-A) 2 + 2 - 3 = 1
            // 先に 3 を引いて 0 で切ってから 2 を足すと 2 になってしまう
            var match = StartWithCost(2, PieceKind.King, new[] { Treasury, BorrowedTime });
            var player = match.GetPlayer(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player1, BorrowedTime), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, Treasury), Is.EqualTo(MatchActionResult.Success));

            SkipRound(match);

            Assert.That(player.RemainingCost, Is.EqualTo(1));
        }

        [Test]
        public void 借り物の時間の次の手番の分はナイトの持ち越しを足したあとに引く()
        {
            var match = Start(PieceKind.Knight, (3, 1), PieceKind.King, (0, 7), new[] { BorrowedTime }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, BorrowedTime);

            SkipRound(match);

            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost + 1 - 3));
        }

        // ---- 王の関所 ----

        [Test]
        public void 王の関所は相手の次の手番のコストを2減らし_自分の次の手番のコストを2増やす()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { TollGate }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            var opponent = match.GetPlayer(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, TollGate), Is.EqualTo(MatchActionResult.Success));
            Assert.That(Active(player), Is.EqualTo(new[] { new LastingEffect(LastingEffectKind.NextTurnCostBonus, 2, LastingEffectExpiry.OwnTurnStart) }));
            Assert.That(Active(opponent), Is.EqualTo(new[] { new LastingEffect(LastingEffectKind.NextTurnCostPenalty, 2, LastingEffectExpiry.OwnTurnStart) }));
            match.EndTurn(PlayerSide.Player1);
            Assert.That(opponent.RemainingCost, Is.EqualTo(TurnCost - 2));

            match.EndTurn(PlayerSide.Player2);
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost + 2));

            match.EndTurn(PlayerSide.Player1);
            Assert.That(opponent.RemainingCost, Is.EqualTo(TurnCost));
            match.EndTurn(PlayerSide.Player2);
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost));
        }

        [Test]
        public void 王の関所は1回の手番に1枚だけ使える()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { TollGate, TollGate }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, TollGate), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, TollGate), Is.EqualTo(MatchActionResult.CannotApply));
        }

        [Test]
        public void 王の関所の自分の分は宝物庫の扉と重なる()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { Treasury, TollGate }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, TollGate);
            match.TryUseCard(PlayerSide.Player1, Treasury);

            SkipRound(match);

            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost + 4));
        }

        [Test]
        public void 王の関所の相手の分は相手が自分で使った借り物の時間と重なる()
        {
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { TollGate, TollGate }, new[] { BorrowedTime });
            var opponent = match.GetPlayer(PlayerSide.Player2);
            match.TryUseCard(PlayerSide.Player1, TollGate);
            match.EndTurn(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player2, BorrowedTime);
            match.EndTurn(PlayerSide.Player2);
            match.TryUseCard(PlayerSide.Player1, TollGate);

            match.EndTurn(PlayerSide.Player1);

            Assert.That(opponent.RemainingCost, Is.EqualTo(TurnCost - 2 - 3));
        }
    }
}
