using System;
using System.Linq;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// 山札の上を見て並べ直す操作と、捨て札から手札に加える操作 (古い地図・拾い物のため、#136) の PlayerCards と DeckPile のテスト
    /// </summary>
    public class PlayerCardsChoiceTests
    {
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>1〜cardCount の山札 (シャッフルしない、末尾が一番上) の手札を作る</summary>
        private static PlayerCards<int> Make(int cardCount)
        {
            var pile = new DeckPile<int>(Enumerable.Range(1, cardCount), new CardEffectTests.NoShuffleRandom());
            var cost = new TurnCost(new FixedCostSupply(10));
            cost.StartTurn(1);
            var cards = new PlayerCards<int>(pile, cost, Config);
            cards.StartTurn();
            return cards;
        }

        [Test]
        public void 山札の上を見ても山札は変わらない()
        {
            var cards = Make(5);

            Assert.That(cards.PeekDeck(0), Is.EqualTo(5));
            Assert.That(cards.PeekDeck(2), Is.EqualTo(3));
            Assert.That(cards.DeckCount, Is.EqualTo(5));
            Assert.Throws<ArgumentOutOfRangeException>(() => cards.PeekDeck(5));
            Assert.Throws<ArgumentOutOfRangeException>(() => cards.PeekDeck(-1));
        }

        [Test]
        public void 山札の上から1枚を手札に加え_残りを指定の順で上に戻す()
        {
            var cards = Make(5);

            // 上から 5, 4, 3 を見て 4 を手札に、3, 5 の順に上から戻す
            Assert.That(cards.TakeFromDeckTop(3, 1, new[] { 2, 0 }), Is.True);

            Assert.That(cards.Hand, Is.EqualTo(new[] { 4 }));
            Assert.That(cards.PeekDeck(0), Is.EqualTo(3));
            Assert.That(cards.PeekDeck(1), Is.EqualTo(5));
            Assert.That(cards.PeekDeck(2), Is.EqualTo(2));
            Assert.That(cards.DeckCount, Is.EqualTo(4));
            Assert.That(cards.DrawsThisTurn, Is.EqualTo(0));
        }

        [Test]
        public void 山札の上から手札に加える操作は手札が上限なら何も変えない()
        {
            var cards = Make(10);
            cards.DrawFree(Config.HandLimit);

            Assert.That(cards.TakeFromDeckTop(2, 0, new[] { 1 }), Is.False);

            Assert.That(cards.Hand.Count, Is.EqualTo(Config.HandLimit));
            Assert.That(cards.DeckCount, Is.EqualTo(10 - Config.HandLimit));
        }

        [Test]
        public void 山札の上から手札に加える操作は正しくない指定を例外にする()
        {
            var cards = Make(2);

            Assert.Throws<ArgumentOutOfRangeException>(() => cards.TakeFromDeckTop(3, 0, new[] { 1, 2 }));
            Assert.Throws<ArgumentException>(() => cards.TakeFromDeckTop(2, 0, new[] { 0 }));
            // 残りがあるのに戻す順がないのは、並びが足りないのと同じ
            Assert.Throws<ArgumentException>(() => cards.TakeFromDeckTop(2, 0, null));
            Assert.That(cards.DeckCount, Is.EqualTo(2));
        }

        [Test]
        public void 見た札が1枚なら戻す順はnullでもよい()
        {
            var cards = Make(5);

            Assert.That(cards.TakeFromDeckTop(1, 0, null), Is.True);

            Assert.That(cards.Hand, Is.EqualTo(new[] { 5 }));
            Assert.That(cards.DeckCount, Is.EqualTo(4));
        }

        [TestCase(3, 0, new[] { 1, 2 }, true)]
        [TestCase(3, 2, new[] { 1, 0 }, true)]
        [TestCase(1, 0, new int[0], true)]
        [TestCase(3, 3, new[] { 1, 2 }, false)]
        [TestCase(3, 0, new[] { 1 }, false)]
        [TestCase(3, 0, new[] { 2, 2 }, false)]
        [TestCase(3, 0, new[] { 0, 1 }, false)]
        [TestCase(0, 0, new int[0], false)]
        [TestCase(1, 0, null, true)]
        [TestCase(3, 0, null, false)]
        public void 見た札の選び方が正しいかを確かめられる(int count, int pick, int[] returnOrder, bool valid)
        {
            Assert.That(PlayerCards<int>.IsValidDeckTopChoice(count, pick, returnOrder), Is.EqualTo(valid));
        }

        [Test]
        public void 捨て札の位置のカードを手札に加える()
        {
            var cards = Make(5);
            cards.DrawFree(3);
            cards.Discard(5);
            cards.Discard(4);
            Assert.That(cards.DiscardPile, Is.EqualTo(new[] { 5, 4 }));

            Assert.That(cards.TakeFromDiscard(1), Is.True);

            Assert.That(cards.Hand, Is.EqualTo(new[] { 3, 4 }));
            Assert.That(cards.DiscardPile, Is.EqualTo(new[] { 5 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => cards.TakeFromDiscard(1));
        }

        [Test]
        public void 捨て札から手札に加える操作は手札が上限なら何も変えない()
        {
            var cards = Make(10);
            cards.DrawFree(Config.HandLimit);
            cards.Discard(10);
            cards.DrawFree(1);

            Assert.That(cards.TakeFromDiscard(0), Is.False);

            Assert.That(cards.DiscardPile, Is.EqualTo(new[] { 10 }));
        }
    }
}
