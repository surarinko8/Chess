using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Moves;
using Chess.Core.Pieces;
using Chess.Core.Timings;
using NUnit.Framework;
using static Chess.Core.Tests.Cards.LastingEffectMatches;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// 使ってから選ぶ段階に入るカード (古い地図・拾い物、仕様書「カード一覧」) のテスト (#136、docs/decisions/0036)
    /// 使うとコストを払い、試合が選ぶ途中になる 選ぶまでほかの操作はできない (ユーザーの判断)
    /// </summary>
    public class CardChoiceCardTests
    {
        /// <summary>古い地図</summary>
        private static Card OldMap => CardCatalog.Get(CardCatalog.CommonOldMap);

        /// <summary>拾い物</summary>
        private static Card Scavenger => CardCatalog.Get(CardCatalog.CommonScavenger);

        /// <summary>仮の札 (コスト 0、何もしない)</summary>
        private static Card Filler => CardEffectTests.Filler;

        /// <summary>見分けるための札 (中身は使わない)</summary>
        private static Card A => CardCatalog.Get(CardCatalog.CommonBottles);

        /// <summary>見分けるための札</summary>
        private static Card B => CardCatalog.Get(CardCatalog.CommonSignalFire);

        /// <summary>見分けるための札</summary>
        private static Card C => CardCatalog.Get(CardCatalog.CommonLogs);

        /// <summary>
        /// 1P (キング) が (3, 1)、2P (キング) が (0, 7) の試合を始める 1P の手札は deck1 の末尾 3 枚、山札はその下 (末尾側が上)
        /// fillers は山札の一番下に積む仮の札の枚数
        /// </summary>
        private static Match<Card> StartKing(Card[] deck1, int fillers = 10, IEnumerable<TimingRule> rules = null)
        {
            return Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), deck1, new Card[0], fillers: fillers, rules: rules);
        }

        /// <summary>選ぶ段階の候補</summary>
        private static List<Card> Candidates(Match<Card> match)
        {
            var results = new List<Card>();
            match.GetCardChoiceCandidates(results);
            return results;
        }

        /// <summary>カード効果適用終了時とドロー時を記録する処理</summary>
        private sealed class Log : TimingRule
        {
            /// <summary>カード効果適用終了時に渡されたカード</summary>
            public readonly List<Card> EffectEnds = new List<Card>();

            /// <summary>ドロー時の回数</summary>
            public int Draws;

            /// <summary>カードを記録する</summary>
            public override void OnCardEffectEnd(CardEffectEndArgs args)
            {
                EffectEnds.Add(args.Card);
            }

            /// <summary>回数を数える</summary>
            public override void OnDraw(DrawArgs args)
            {
                Draws++;
            }
        }

        // ---- 値 ----

        [TestCase(CardCatalog.CommonOldMap, "古い地図", 1, true)]
        [TestCase(CardCatalog.CommonScavenger, "拾い物", 2, false)]
        public void 仕様書の名前とコストを持つ共通の特殊カードで_行き先は選ばない(string id, string name, int cost, bool reordersRest)
        {
            var card = CardCatalog.Get(id);

            Assert.That(card.Name, Is.EqualTo(name));
            Assert.That(card.Kind, Is.EqualTo(CardKind.Special));
            Assert.That(card.Cost, Is.EqualTo(cost));
            Assert.That(card.DeckType, Is.EqualTo(DeckType.Common));
            Assert.That(card.UsesDestination, Is.False);
            Assert.That(((CardChoiceEffect)card.Effects[0]).ReordersRest, Is.EqualTo(reordersRest));
        }

        // ---- 古い地図 ----

        [Test]
        public void 古い地図を使うとコストを払って選ぶ段階に入り_候補はデッキの上から3枚()
        {
            // 山札の上は A、B、C の順
            var match = StartKing(new[] { C, B, A, Filler, Filler, OldMap });
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, OldMap), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.HasCardChoice, Is.True);
            Assert.That(match.CardChoiceCard, Is.SameAs(OldMap));
            Assert.That(match.CardChoiceReordersRest, Is.True);
            Assert.That(Candidates(match), Is.EqualTo(new[] { A, B, C }));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 1));
            Assert.That(player.HandCount, Is.EqualTo(2));
            Assert.That(player.Discard, Is.EqualTo(new[] { OldMap }));
        }

        [Test]
        public void 古い地図で選ぶまでほかの操作はできない()
        {
            var match = StartKing(new[] { C, B, A, Filler, Filler, OldMap });
            match.TryUseCard(PlayerSide.Player1, OldMap);

            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.CardChoicePending));
            Assert.That(match.TryUseCard(PlayerSide.Player1, Filler), Is.EqualTo(MatchActionResult.CardChoicePending));
            Assert.That(match.CheckUseCard(PlayerSide.Player1, Filler), Is.EqualTo(MatchActionResult.CardChoicePending));
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 2)), Is.EqualTo(MatchActionResult.CardChoicePending));
            Assert.That(match.EndTurn(PlayerSide.Player1), Is.EqualTo(MatchActionResult.CardChoicePending));
            var options = new List<MoveOption> { new MoveOption(new BoardPosition(0, 0), 1) };
            match.GetMoveOptions(options);
            Assert.That(options, Is.Empty);
            Assert.That(match.TryChooseCard(PlayerSide.Player2, 0, new[] { 1, 2 }), Is.EqualTo(MatchActionResult.NotYourTurn));
            Assert.That(match.HasCardChoice, Is.True);
        }

        [Test]
        public void 古い地図は選んだ1枚を手札に加え_残りを指定の順でデッキの上に戻す()
        {
            var match = StartKing(new[] { C, B, A, Filler, Filler, OldMap });
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, OldMap);

            // B (位置 1) を手札に加え、C (位置 2)、A (位置 0) の順に上から戻す
            Assert.That(match.TryChooseCard(PlayerSide.Player1, 1, new[] { 2, 0 }), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.HasCardChoice, Is.False);
            Assert.That(match.CardChoiceCard, Is.Null);
            Assert.That(player.Hand, Is.EqualTo(new[] { Filler, Filler, B }));
            // 引くと戻した順に出る
            match.TryDraw(PlayerSide.Player1);
            match.TryDraw(PlayerSide.Player1);
            Assert.That(player.Hand, Is.EqualTo(new[] { Filler, Filler, B, C, A }));
        }

        [Test]
        public void 古い地図で手札に加えるのは引くのではなく_ドロー時を通らずドローの回数にも数えない()
        {
            var log = new Log();
            var match = StartKing(new[] { C, B, A, Filler, Filler, OldMap }, rules: new[] { log });
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, OldMap);

            match.TryChooseCard(PlayerSide.Player1, 0, new[] { 1, 2 });

            Assert.That(log.Draws, Is.EqualTo(0));
            Assert.That(player.NextDrawCost, Is.EqualTo(1));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 1));
        }

        [Test]
        public void 古い地図のカード効果適用終了時は選んだあとに知らせる()
        {
            var log = new Log();
            var match = StartKing(new[] { C, B, A, Filler, Filler, OldMap }, rules: new[] { log });
            match.TryUseCard(PlayerSide.Player1, OldMap);
            Assert.That(log.EffectEnds, Is.Empty);

            match.TryChooseCard(PlayerSide.Player1, 0, new[] { 2, 1 });

            Assert.That(log.EffectEnds, Is.EqualTo(new[] { OldMap }));
        }

        [TestCase(3, new[] { 1, 2 })]
        [TestCase(-1, new[] { 1, 2 })]
        [TestCase(0, new[] { 1 })]
        [TestCase(0, new[] { 1, 1 })]
        [TestCase(0, new[] { 0, 1 })]
        [TestCase(0, new[] { 1, 3 })]
        [TestCase(0, new[] { 1, 2, 2 })]
        [TestCase(0, null)]
        public void 古い地図の正しくない選び方は断り_何も変えずに選ぶ途中のまま(int pick, int[] returnOrder)
        {
            var match = StartKing(new[] { C, B, A, Filler, Filler, OldMap });
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, OldMap);

            Assert.That(match.TryChooseCard(PlayerSide.Player1, pick, returnOrder), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(match.HasCardChoice, Is.True);
            Assert.That(player.HandCount, Is.EqualTo(2));
            Assert.That(Candidates(match), Is.EqualTo(new[] { A, B, C }));
        }

        [Test]
        public void 古い地図はデッキが3枚より少なければあるだけ見て_捨て札は切り直さない()
        {
            // 最初に 3 枚引いたあと、山札は A、B の 2 枚だけ
            var match = StartKing(new[] { B, A, Filler, Filler, OldMap }, fillers: 0);
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, OldMap);
            Assert.That(Candidates(match), Is.EqualTo(new[] { A, B }));

            Assert.That(match.TryChooseCard(PlayerSide.Player1, 1, new[] { 0 }), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.Hand, Is.EqualTo(new[] { Filler, Filler, B }));
            Assert.That(player.DeckCount, Is.EqualTo(1));
            Assert.That(player.Discard, Is.EqualTo(new[] { OldMap }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void 古い地図はデッキが1枚でも選ぶ段階に入り_戻す順は空でもnullでもよい(bool nullOrder)
        {
            // 候補が 1 枚だけでも選ぶ段階に入る (ユーザーの判断、#136) 残りがないので、戻す順は null も空の一覧と同じに受ける
            var match = StartKing(new[] { A, Filler, Filler, OldMap }, fillers: 0);
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, OldMap);
            Assert.That(match.HasCardChoice, Is.True);
            Assert.That(Candidates(match), Is.EqualTo(new[] { A }));

            Assert.That(match.TryChooseCard(PlayerSide.Player1, 0, nullOrder ? null : new int[0]), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.Hand, Is.EqualTo(new[] { Filler, Filler, A }));
            Assert.That(player.DeckCount, Is.EqualTo(0));
            Assert.That(match.HasCardChoice, Is.False);
        }

        [Test]
        public void 古い地図はデッキが空なら効果はないが使え_選ぶ段階に入らない()
        {
            // 0 枚なら効果はないが使える (ユーザーの判断、#136、docs/decisions/0024 の「効果がないとわかっていても使える」)
            var log = new Log();
            var match = StartKing(new[] { Filler, Filler, OldMap }, fillers: 0, rules: new[] { log });
            var player = match.GetPlayer(PlayerSide.Player1);
            Assert.That(match.CheckUseCard(PlayerSide.Player1, OldMap), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.TryUseCard(PlayerSide.Player1, OldMap), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.HasCardChoice, Is.False);
            Assert.That(player.HandCount, Is.EqualTo(2));
            Assert.That(log.EffectEnds, Is.EqualTo(new[] { OldMap }));
            Assert.That(match.EndTurn(PlayerSide.Player1), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 選ぶ段階の途中でなければカードを選べず_候補もない()
        {
            var match = StartKing(new[] { C, B, A, Filler, Filler, OldMap });

            Assert.That(match.TryChooseCard(PlayerSide.Player1, 0, new[] { 1, 2 }), Is.EqualTo(MatchActionResult.NoCardChoice));
            Assert.That(Candidates(match), Is.Empty);
            Assert.That(match.CardChoiceReordersRest, Is.False);
        }

        // ---- 拾い物 ----

        [Test]
        public void 拾い物はほかに捨て札がなければ使えない()
        {
            var match = StartKing(new[] { Filler, Filler, Scavenger });
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.CheckUseCard(PlayerSide.Player1, Scavenger), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryUseCard(PlayerSide.Player1, Scavenger), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(player.HandCount, Is.EqualTo(3));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost));
        }

        [Test]
        public void 拾い物は使った拾い物自身を除いた捨て札から1枚を選んで手札に加える()
        {
            var borrowed = CardCatalog.Get(CardCatalog.CommonBorrowedTime);
            var match = StartKing(new[] { Filler, borrowed, Scavenger });
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, borrowed);
            match.TryUseCard(PlayerSide.Player1, Filler);

            Assert.That(match.TryUseCard(PlayerSide.Player1, Scavenger), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.HasCardChoice, Is.True);
            Assert.That(match.CardChoiceReordersRest, Is.False);
            Assert.That(Candidates(match), Is.EqualTo(new[] { borrowed, Filler }));
            // 使った拾い物自身は候補の外 (末尾)
            Assert.That(match.TryChooseCard(PlayerSide.Player1, 2), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(match.TryChooseCard(PlayerSide.Player1, 0), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.Hand, Is.EqualTo(new[] { borrowed }));
            Assert.That(player.Discard, Is.EqualTo(new[] { Filler, Scavenger }));
            Assert.That(match.HasCardChoice, Is.False);
        }

        [Test]
        public void 拾い物は戻す順を受け取らない()
        {
            var match = StartKing(new[] { Filler, Filler, Scavenger });
            match.TryUseCard(PlayerSide.Player1, Filler);
            match.TryUseCard(PlayerSide.Player1, Scavenger);

            Assert.That(match.TryChooseCard(PlayerSide.Player1, 0, new[] { 0 }), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryChooseCard(PlayerSide.Player1, 0, new int[0]), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 拾い物は戻す順がnullでも選べる()
        {
            var match = StartKing(new[] { Filler, Filler, Scavenger });
            match.TryUseCard(PlayerSide.Player1, Filler);
            match.TryUseCard(PlayerSide.Player1, Scavenger);

            Assert.That(match.TryChooseCard(PlayerSide.Player1, 0, null), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 拾い物は前に使った別の拾い物なら選べる()
        {
            // 選べないのは使ったその 1 枚だけ (同じカードの別の 1 枚は捨て札にある札として選べる)
            var match = StartKing(new[] { Filler, Scavenger, Scavenger });
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, Filler);
            match.TryUseCard(PlayerSide.Player1, Scavenger);
            match.TryChooseCard(PlayerSide.Player1, 0);
            Assert.That(player.Discard, Is.EqualTo(new[] { Scavenger }));

            Assert.That(match.TryUseCard(PlayerSide.Player1, Scavenger), Is.EqualTo(MatchActionResult.Success));

            Assert.That(Candidates(match), Is.EqualTo(new[] { Scavenger }));
        }

        [Test]
        public void 捨て札は相手からも読める()
        {
            // 捨て札は自分も相手も見られる (公開、ユーザーの判断、#136)
            var match = StartKing(new[] { Filler, Filler, Scavenger });
            match.TryUseCard(PlayerSide.Player1, Filler);
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.GetPlayer(PlayerSide.Player1).Discard, Is.EqualTo(new[] { Filler }));
        }
    }
}
