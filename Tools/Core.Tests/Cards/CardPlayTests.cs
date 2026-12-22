using System;
using System.Linq;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    /// <summary>手札のカードをコストを払って使う (PlayerCards.TryPlay) のテスト。</summary>
    public class CardPlayTests
    {
        private static PlayerCards<int> MakeWithHand(int handSize, int cost, out TurnCost turnCost)
        {
            var pile = new DeckPile<int>(Enumerable.Range(1, 10), new Random(1));
            turnCost = new TurnCost(new FixedCostSupply(cost));
            turnCost.StartTurn(1);
            var cards = new PlayerCards<int>(pile, turnCost, GameConfig.Standard);
            cards.StartTurn();
            cards.DrawFree(handSize);
            return cards;
        }

        [Test]
        public void コストが足りれば払って使え_手札から捨て札に移る()
        {
            var cards = MakeWithHand(3, 5, out var cost);
            var card = cards.Hand[1];

            var result = cards.TryPlay(card, 2);

            Assert.That(result, Is.EqualTo(PlayResult.Success));
            Assert.That(cost.Remaining, Is.EqualTo(3));
            Assert.That(cards.Hand, Does.Not.Contain(card));
            Assert.That(cards.Hand.Count, Is.EqualTo(2));
            Assert.That(cards.DiscardCount, Is.EqualTo(1));
        }

        [Test]
        public void コストが足りなければ使えず_手札もコストも捨て札も変わらない()
        {
            var cards = MakeWithHand(3, 1, out var cost);
            var before = cards.Hand.ToList();

            var result = cards.TryPlay(before[0], 2);

            Assert.That(result, Is.EqualTo(PlayResult.NotEnoughCost));
            Assert.That(cost.Remaining, Is.EqualTo(1));
            Assert.That(cards.Hand, Is.EqualTo(before));
            Assert.That(cards.DiscardCount, Is.EqualTo(0));
        }

        [Test]
        public void 残りとちょうど同じコストなら使える()
        {
            var cards = MakeWithHand(1, 2, out var cost);

            Assert.That(cards.TryPlay(cards.Hand[0], 2), Is.EqualTo(PlayResult.Success));
            Assert.That(cost.Remaining, Is.EqualTo(0));
        }

        [Test]
        public void 手札にないカードは使えず_コストも払わない()
        {
            var cards = MakeWithHand(1, 5, out var cost);

            var result = cards.TryPlay(999, 1);

            Assert.That(result, Is.EqualTo(PlayResult.NotInHand));
            Assert.That(cost.Remaining, Is.EqualTo(5));
            Assert.That(cards.Hand.Count, Is.EqualTo(1));
            Assert.That(cards.DiscardCount, Is.EqualTo(0));
        }

        [Test]
        public void 使ってもドロー回数は変わらない()
        {
            var cards = MakeWithHand(2, 5, out _);

            cards.TryPlay(cards.Hand[0], 1);

            Assert.That(cards.DrawsThisTurn, Is.EqualTo(0));
            Assert.That(cards.NextDrawCost(), Is.EqualTo(1));
        }

        [Test]
        public void 負のコストを渡すと例外で何も変わらない()
        {
            var cards = MakeWithHand(1, 5, out var cost);

            Assert.Throws<ArgumentOutOfRangeException>(() => cards.TryPlay(cards.Hand[0], -1));
            Assert.That(cost.Remaining, Is.EqualTo(5));
            Assert.That(cards.Hand.Count, Is.EqualTo(1));
        }
    }
}
