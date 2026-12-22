using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    /// <summary>カードを使う入り口 (CardActions.TryUse) のテスト。</summary>
    public class CardActionsTests
    {
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>効果を与えた回数と、そのときの手札・捨て札・コストの残りを記録する仮のカード。</summary>
        private sealed class RecordingCard : SpecialCard
        {
            public bool Applicable = true;
            public int AppliedCount;
            public PlayerCards<Card> Owner;
            public bool WasInHandWhenApplied;
            public int DiscardCountWhenApplied;
            public TurnCost TurnCost;
            public int CostRemainingWhenApplied;
            public CardContext LastContext;

            public RecordingCard(int cost) : base("仮の特殊", cost, DeckType.Common)
            {
            }

            public override bool CanApply(CardContext context) => Applicable;

            protected override void Apply(CardContext context)
            {
                AppliedCount++;
                LastContext = context;
                WasInHandWhenApplied = Owner.Hand.Contains<Card>(this);
                DiscardCountWhenApplied = Owner.DiscardCount;
                CostRemainingWhenApplied = TurnCost.Remaining;
            }
        }

        private static PlayerCards<Card> MakeWithHand(IEnumerable<Card> hand, int cost, out TurnCost turnCost)
        {
            var pile = new DeckPile<Card>(hand, new Random(1));
            turnCost = new TurnCost(new FixedCostSupply(cost));
            turnCost.StartTurn(1);
            var cards = new PlayerCards<Card>(pile, turnCost, Config);
            cards.StartTurn();
            cards.DrawFree(Config.HandLimit);
            return cards;
        }

        private static CardContext MakeContext()
        {
            var board = new GameBoard(Config);
            var piece = new Piece(PieceKind.Bishop, PlayerSide.Player1, Config);
            board.Place(piece, new BoardPosition(0, 0));
            return new CardContext(piece, board);
        }

        [Test]
        public void 使うとコストを払い_捨て札に置いてから効果を与える()
        {
            var card = new RecordingCard(2);
            var cards = MakeWithHand(new Card[] { card }, 5, out var cost);
            card.Owner = cards;
            card.TurnCost = cost;
            var context = MakeContext();

            var result = CardActions.TryUse(cards, card, context);

            Assert.That(result, Is.EqualTo(PlayResult.Success));
            Assert.That(cost.Remaining, Is.EqualTo(3));
            Assert.That(cards.Hand, Does.Not.Contain(card));
            Assert.That(cards.DiscardCount, Is.EqualTo(1));
            Assert.That(card.AppliedCount, Is.EqualTo(1));
            Assert.That(card.LastContext, Is.SameAs(context));
            // 効果を与えるときには、もうコストを払い、手札から捨て札に移っている (#21 で決めた順番)。
            Assert.That(card.CostRemainingWhenApplied, Is.EqualTo(3));
            Assert.That(card.WasInHandWhenApplied, Is.False);
            Assert.That(card.DiscardCountWhenApplied, Is.EqualTo(1));
        }

        [Test]
        public void 効果を与えられないカードは使えず_何も変わらない()
        {
            var card = new RecordingCard(1) { Applicable = false };
            var cards = MakeWithHand(new Card[] { card }, 5, out var cost);
            card.Owner = cards;

            var result = CardActions.TryUse(cards, card, MakeContext());

            Assert.That(result, Is.EqualTo(PlayResult.CannotApply));
            Assert.That(cost.Remaining, Is.EqualTo(5));
            Assert.That(cards.Hand, Does.Contain(card));
            Assert.That(cards.DiscardCount, Is.EqualTo(0));
            Assert.That(card.AppliedCount, Is.EqualTo(0));
        }

        [Test]
        public void コストが足りなければ使えず_効果も与えない()
        {
            var card = new RecordingCard(3);
            var cards = MakeWithHand(new Card[] { card }, 2, out var cost);
            card.Owner = cards;

            var result = CardActions.TryUse(cards, card, MakeContext());

            Assert.That(result, Is.EqualTo(PlayResult.NotEnoughCost));
            Assert.That(cost.Remaining, Is.EqualTo(2));
            Assert.That(cards.Hand, Is.EqualTo(new Card[] { card }));
            Assert.That(cards.DiscardCount, Is.EqualTo(0));
            Assert.That(card.AppliedCount, Is.EqualTo(0));
        }

        [Test]
        public void 手札にないカードは使えず_効果も与えない()
        {
            var inHand = new RecordingCard(1);
            var notInHand = new RecordingCard(1);
            var cards = MakeWithHand(new Card[] { inHand }, 5, out var cost);
            notInHand.Owner = cards;

            var result = CardActions.TryUse(cards, notInHand, MakeContext());

            Assert.That(result, Is.EqualTo(PlayResult.NotInHand));
            Assert.That(cost.Remaining, Is.EqualTo(5));
            Assert.That(cards.Hand, Is.EqualTo(new Card[] { inHand }));
            Assert.That(cards.DiscardCount, Is.EqualTo(0));
            Assert.That(notInHand.AppliedCount, Is.EqualTo(0));
        }

        [Test]
        public void カードの型を絞った手札からも使える()
        {
            // #23 の Match<TCard> が where TCard : Card を付けるだけで呼べるよう、TryUse はジェネリックにしてある。
            var card = new HealCard("仮の回復", 1, DeckType.Bishop, 3);
            var pile = new DeckPile<HealCard>(new[] { card }, new Random(1));
            var cost = new TurnCost(new FixedCostSupply(5));
            cost.StartTurn(1);
            var cards = new PlayerCards<HealCard>(pile, cost, Config);
            cards.DrawFree(1);
            var context = MakeContext();
            context.User.Health.Damage(5);

            var result = CardActions.TryUse(cards, card, context);

            Assert.That(result, Is.EqualTo(PlayResult.Success));
            Assert.That(context.User.Health.Current, Is.EqualTo(18));
            Assert.That(cost.Remaining, Is.EqualTo(4));
            Assert.That(cards.Hand.Count, Is.EqualTo(0));
            Assert.That(cards.DiscardCount, Is.EqualTo(1));
        }

        [Test]
        public void 引数がnullなら例外()
        {
            var card = new RecordingCard(1);
            var cards = MakeWithHand(new Card[] { card }, 5, out _);
            var context = MakeContext();

            Assert.Throws<ArgumentNullException>(() => CardActions.TryUse(null, card, context));
            Assert.Throws<ArgumentNullException>(() => CardActions.TryUse(cards, null, context));
            Assert.Throws<ArgumentNullException>(() => CardActions.TryUse(cards, card, null));
        }

        [Test]
        public void 場面は使った駒と盤を持つ_nullなら例外()
        {
            var board = new GameBoard(Config);
            var piece = new Piece(PieceKind.Pawn, PlayerSide.Player2, Config);

            var context = new CardContext(piece, board);

            Assert.That(context.User, Is.SameAs(piece));
            Assert.That(context.Board, Is.SameAs(board));
            Assert.Throws<ArgumentNullException>(() => new CardContext(null, board));
            Assert.Throws<ArgumentNullException>(() => new CardContext(piece, null));
        }

        [Test]
        public void 同じカードは同じインスタンスで表し_デッキ検査は参照で数える()
        {
            // docs/decisions/0018: 同じ定義のインスタンスを使い回し、参照で比べる (Equals は上書きしない)。
            var cards = new List<Card>();
            for (var i = 0; i < 10; i++)
            {
                var card = new HealCard("仮の回復" + i, 1, DeckType.Common, 1);
                cards.Add(card);
                cards.Add(card);
                cards.Add(card);
            }
            Assert.That(DeckRules.IsValid(cards, Config), Is.True);

            // 4 枚目に同じインスタンスを入れると無効。
            cards[29] = cards[0];
            Assert.That(DeckRules.IsValid(cards, Config), Is.False);
        }

        [Test]
        public void 同じ内容でも別に作ったインスタンスは別のカードとして数える()
        {
            var a = new HealCard("同じ名前", 1, DeckType.Common, 1);
            var b = new HealCard("同じ名前", 1, DeckType.Common, 1);

            Assert.That(a, Is.Not.EqualTo(b));
        }
    }
}
