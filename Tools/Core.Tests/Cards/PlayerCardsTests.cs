using System;
using System.Linq;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    public class PlayerCardsTests
    {
        private static readonly GameConfig Config = GameConfig.Standard;

        private static PlayerCards<int> Make(int cardCount, int cost, out TurnCost turnCost, int seed = 1)
        {
            var pile = new DeckPile<int>(Enumerable.Range(1, cardCount), new Random(seed));
            turnCost = new TurnCost(new FixedCostSupply(cost));
            turnCost.StartTurn(1);
            var cards = new PlayerCards<int>(pile, turnCost, Config);
            cards.StartTurn();
            return cards;
        }

        [Test]
        public void ドロー_1枚目は1コスト_2枚目以降は2コスト()
        {
            var cards = Make(10, 10, out var cost);

            Assert.That(cards.TryDraw(), Is.EqualTo(DrawResult.Success));
            Assert.That(cost.Remaining, Is.EqualTo(9));
            Assert.That(cards.TryDraw(), Is.EqualTo(DrawResult.Success));
            Assert.That(cost.Remaining, Is.EqualTo(7));
            Assert.That(cards.TryDraw(), Is.EqualTo(DrawResult.Success));
            Assert.That(cost.Remaining, Is.EqualTo(5));
            Assert.That(cards.Hand.Count, Is.EqualTo(3));
        }

        [Test]
        public void 手番を始め直すと1枚目の1コストに戻る()
        {
            var cards = Make(10, 10, out _);
            cards.TryDraw();
            cards.TryDraw();

            cards.StartTurn();

            Assert.That(cards.NextDrawCost(), Is.EqualTo(1));
        }

        [Test]
        public void コストが足りないとドローは失敗し何も変わらない()
        {
            var cards = Make(10, 1, out var cost);
            cards.TryDraw();

            var result = cards.TryDraw();

            Assert.That(result, Is.EqualTo(DrawResult.NotEnoughCost));
            Assert.That(cost.Remaining, Is.EqualTo(0));
            Assert.That(cards.Hand.Count, Is.EqualTo(1));
            Assert.That(cards.DeckCount, Is.EqualTo(9));
        }

        [Test]
        public void 手札が上限のときはドローできずコストも払わない()
        {
            var cards = Make(20, 100, out var cost);
            cards.DrawFree(5);

            var result = cards.TryDraw();

            Assert.That(result, Is.EqualTo(DrawResult.HandFull));
            Assert.That(cost.Remaining, Is.EqualTo(100));
            Assert.That(cards.Hand.Count, Is.EqualTo(5));
            Assert.That(cards.DeckCount, Is.EqualTo(15));
        }

        [Test]
        public void 山札が切れたら捨て札をシャッフルして山札に戻す()
        {
            var cards = Make(2, 10, out _, seed: 5);
            cards.TryDraw();
            cards.TryDraw();
            var used = cards.Hand.ToList();
            foreach (var c in used)
            {
                cards.Discard(c);
            }
            Assert.That(cards.DeckCount, Is.EqualTo(0));
            Assert.That(cards.DiscardCount, Is.EqualTo(2));

            var result = cards.TryDraw();

            Assert.That(result, Is.EqualTo(DrawResult.Success));
            Assert.That(cards.DiscardCount, Is.EqualTo(0));
            Assert.That(cards.DeckCount, Is.EqualTo(1));
            Assert.That(used, Does.Contain(cards.Hand[0]));
        }

        [Test]
        public void 戻すときのシャッフルは同じシードなら同じ並びになる()
        {
            int[] Run()
            {
                var pile = new DeckPile<int>(Enumerable.Empty<int>(), new Random(42));
                foreach (var i in Enumerable.Range(1, 10))
                {
                    pile.AddToDiscard(i);
                }
                var result = new int[10];
                for (var i = 0; i < 10; i++)
                {
                    pile.TryTakeTop(out result[i]);
                }
                return result;
            }

            var a = Run();
            var b = Run();

            Assert.That(a, Is.EqualTo(b));
            Assert.That(a.OrderBy(x => x), Is.EqualTo(Enumerable.Range(1, 10)));
            Assert.That(a, Is.Not.EqualTo(Enumerable.Range(1, 10).ToArray()));
        }

        [Test]
        public void 山札も捨て札も空ならドローは失敗しコストも払わない()
        {
            var cards = Make(0, 10, out var cost);

            Assert.That(cards.TryDraw(), Is.EqualTo(DrawResult.NoCards));
            Assert.That(cost.Remaining, Is.EqualTo(10));
        }

        [Test]
        public void コストなしのドローは手札の上限で止まりドロー回数を増やさない()
        {
            var cards = Make(20, 0, out _);

            var drawn = cards.DrawFree(8);

            Assert.That(drawn, Is.EqualTo(5));
            Assert.That(cards.DrawsThisTurn, Is.EqualTo(0));
        }

        [Test]
        public void コストなしのドローは引けるカードがなくなったら止まる()
        {
            var cards = Make(2, 0, out _);

            Assert.That(cards.DrawFree(3), Is.EqualTo(2));
        }

        [Test]
        public void 使ったカードは捨て札になる_手札にないカードは捨てられない()
        {
            var cards = Make(5, 0, out _);
            cards.DrawFree(1);
            var card = cards.Hand[0];

            Assert.That(cards.Discard(card), Is.True);
            Assert.That(cards.Hand.Count, Is.EqualTo(0));
            Assert.That(cards.DiscardCount, Is.EqualTo(1));
            Assert.That(cards.Discard(card), Is.False);
        }

        [Test]
        public void 標準設定のデッキと手札の値が決定どおり()
        {
            Assert.That(Config.DeckSize, Is.EqualTo(30));
            Assert.That(Config.MaxCopiesPerCard, Is.EqualTo(3));
            Assert.That(Config.InitialHandSize, Is.EqualTo(3));
            Assert.That(Config.HandLimit, Is.EqualTo(5));
            Assert.That(Config.FirstDrawCost, Is.EqualTo(1));
            Assert.That(Config.ExtraDrawCost, Is.EqualTo(2));
        }

        [Test]
        public void デッキ検査_30枚で同じカードが3枚までなら有効()
        {
            var deck = Enumerable.Range(0, 10).SelectMany(i => new[] { i, i, i }).ToList();

            Assert.That(DeckRules.IsValid(deck, Config), Is.True);
        }

        [Test]
        public void デッキ検査_枚数が違うか4枚入りなら無効()
        {
            var tooFew = Enumerable.Range(0, 29).ToList();
            // 0 を 4 枚、1〜8 を 3 枚ずつ、9 を 2 枚 (計 30 枚)。
            var fourCopies = new[] { 0, 0, 0, 0, 9, 9 }.Concat(Enumerable.Range(1, 8).SelectMany(i => new[] { i, i, i })).ToList();

            Assert.That(DeckRules.IsValid(tooFew, Config), Is.False);
            Assert.That(fourCopies.Count, Is.EqualTo(30));
            Assert.That(DeckRules.IsValid(fourCopies, Config), Is.False);
        }

        [Test]
        public void コスト不足のときは捨て札を山札に戻さない()
        {
            var cards = Make(2, 0, out _);
            cards.DrawFree(2);
            foreach (var c in cards.Hand.ToList())
            {
                cards.Discard(c);
            }

            Assert.That(cards.TryDraw(), Is.EqualTo(DrawResult.NotEnoughCost));
            Assert.That(cards.DiscardCount, Is.EqualTo(2));
            Assert.That(cards.DeckCount, Is.EqualTo(0));
        }

        [Test]
        public void 失敗したドローはドロー回数を増やさない()
        {
            var cards = Make(5, 0, out _);

            cards.TryDraw();

            Assert.That(cards.DrawsThisTurn, Is.EqualTo(0));
        }

        [Test]
        public void 手札が上限で山札も空なら手札上限が返る()
        {
            var cards = Make(5, 10, out _);
            cards.DrawFree(5);

            Assert.That(cards.DeckCount, Is.EqualTo(0));
            Assert.That(cards.TryDraw(), Is.EqualTo(DrawResult.HandFull));
        }

        [Test]
        public void 手札4枚から5枚へのドローは成功する()
        {
            var cards = Make(10, 10, out _);
            cards.DrawFree(4);

            Assert.That(cards.TryDraw(), Is.EqualTo(DrawResult.Success));
            Assert.That(cards.Hand.Count, Is.EqualTo(5));
        }

        [Test]
        public void 引けるカードがなくて失敗したとき手札と山札の枚数は変わらない()
        {
            var cards = Make(0, 10, out _);

            cards.TryDraw();

            Assert.That(cards.Hand.Count, Is.EqualTo(0));
            Assert.That(cards.DeckCount, Is.EqualTo(0));
        }

        [Test]
        public void コストなしのドローに負の枚数を渡すと例外()
        {
            var cards = Make(5, 0, out _);

            Assert.Throws<ArgumentOutOfRangeException>(() => cards.DrawFree(-1));
        }

        [Test]
        public void コンストラクタにnullを渡すと例外()
        {
            var pile = new DeckPile<int>(new int[0], new Random(1));
            var cost = new TurnCost(new FixedCostSupply(1));

            Assert.Throws<ArgumentNullException>(() => new DeckPile<int>(null, new Random(1)));
            Assert.Throws<ArgumentNullException>(() => new DeckPile<int>(new int[0], null));
            Assert.Throws<ArgumentNullException>(() => new PlayerCards<int>(null, cost, Config));
            Assert.Throws<ArgumentNullException>(() => new PlayerCards<int>(pile, null, Config));
            Assert.Throws<ArgumentNullException>(() => new PlayerCards<int>(pile, cost, null));
        }

        [Test]
        public void 山札のシャッフルは同じシードなら同じ並びになる()
        {
            int[] Run(int seed)
            {
                var pile = new DeckPile<int>(Enumerable.Range(1, 10), new Random(seed));
                pile.Shuffle();
                var result = new int[10];
                for (var i = 0; i < 10; i++)
                {
                    pile.TryTakeTop(out result[i]);
                }
                return result;
            }

            Assert.That(Run(7), Is.EqualTo(Run(7)));
            Assert.That(Run(7), Is.Not.EqualTo(Enumerable.Range(1, 10).Reverse().ToArray()));
        }

        [Test]
        public void 設定の値が0以下なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameConfig(5, 5, 5, 5, false, 0, 3, 3, 5, 1, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameConfig(5, 5, 5, 5, false, 30, 3, 3, 5, 0, 2));
        }

        [Test]
        public void 使ったカードはその手番のあいだ記録され_手番を始め直すと消える()
        {
            var cards = Make(10, 10, out _);
            cards.DrawFree(3);
            var used = cards.Hand[0];
            var notUsed = cards.Hand[1];

            cards.TryPlay(used, 1);

            Assert.That(cards.HasPlayedThisTurn(used), Is.True);
            Assert.That(cards.HasPlayedThisTurn(notUsed), Is.False);
            cards.StartTurn();
            Assert.That(cards.HasPlayedThisTurn(used), Is.False);
        }

        [Test]
        public void 使えなかったカードは記録しない()
        {
            var cards = Make(10, 0, out _);
            cards.DrawFree(1);
            var card = cards.Hand[0];

            Assert.That(cards.TryPlay(card, 1), Is.EqualTo(PlayResult.NotEnoughCost));

            Assert.That(cards.HasPlayedThisTurn(card), Is.False);
        }

        [Test]
        public void 手札の上限を読める()
        {
            var cards = Make(10, 0, out _);

            Assert.That(cards.HandLimit, Is.EqualTo(Config.HandLimit));
        }
    }
}
