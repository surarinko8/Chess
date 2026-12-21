using System;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    /// <summary>回復カード (HealCard) のテスト。体力は既存の PieceHealth を使う。</summary>
    public class HealCardTests
    {
        private static readonly GameConfig Config = GameConfig.Standard;

        private static PlayerCards<Card> MakeWithHand(Card card, int cost, out TurnCost turnCost)
        {
            var pile = new DeckPile<Card>(new[] { card }, new Random(1));
            turnCost = new TurnCost(new FixedCostSupply(cost));
            turnCost.StartTurn(1);
            var cards = new PlayerCards<Card>(pile, turnCost, Config);
            cards.StartTurn();
            cards.DrawFree(1);
            return cards;
        }

        private static CardContext MakeContext(out Piece piece)
        {
            var board = new GameBoard(Config);
            piece = new Piece(PieceKind.Bishop, PlayerSide.Player1, Config);
            board.Place(piece, new BoardPosition(3, 0));
            return new CardContext(piece, board);
        }

        [Test]
        public void 回復カードは名前_種類_コスト_デッキタイプ_回復量を持つ()
        {
            var card = new HealCard("仮の回復", 2, DeckType.Bishop, 4);

            Assert.That(card.Name, Is.EqualTo("仮の回復"));
            Assert.That(card.Kind, Is.EqualTo(CardKind.Heal));
            Assert.That(card.Cost, Is.EqualTo(2));
            Assert.That(card.DeckType, Is.EqualTo(DeckType.Bishop));
            Assert.That(card.Amount, Is.EqualTo(4));
        }

        [Test]
        public void 回復量が1未満なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealCard("仮", 1, DeckType.Common, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealCard("仮", 1, DeckType.Common, -3));
        }

        [Test]
        public void 回復カードを使うと使った駒の体力が回復する()
        {
            var card = new HealCard("仮の回復", 2, DeckType.Bishop, 3);
            var cards = MakeWithHand(card, 5, out var cost);
            var context = MakeContext(out var piece);
            piece.Health.Damage(5);

            var result = CardActions.TryUse(cards, card, context);

            Assert.That(result, Is.EqualTo(PlayResult.Success));
            Assert.That(piece.Health.Current, Is.EqualTo(18));
            Assert.That(cost.Remaining, Is.EqualTo(3));
            Assert.That(cards.Hand, Does.Not.Contain(card));
        }

        [Test]
        public void 回復は最大体力を超えない()
        {
            var card = new HealCard("仮の回復", 1, DeckType.Bishop, 5);
            var cards = MakeWithHand(card, 5, out _);
            var context = MakeContext(out var piece);
            piece.Health.Damage(2);

            CardActions.TryUse(cards, card, context);

            Assert.That(piece.Health.Current, Is.EqualTo(20));
        }

        [Test]
        public void 体力が満タンでも使え_コストを払って捨て札になるが体力は変わらない()
        {
            var card = new HealCard("仮の回復", 2, DeckType.Bishop, 3);
            var cards = MakeWithHand(card, 5, out var cost);
            var context = MakeContext(out var piece);

            var result = CardActions.TryUse(cards, card, context);

            Assert.That(result, Is.EqualTo(PlayResult.Success));
            Assert.That(piece.Health.Current, Is.EqualTo(20));
            Assert.That(cost.Remaining, Is.EqualTo(3));
            Assert.That(cards.DiscardCount, Is.EqualTo(1));
        }

        [Test]
        public void 使う前に回復する量を問い合わせられる_満タンなら0()
        {
            var card = new HealCard("仮の回復", 1, DeckType.Bishop, 3);
            var context = MakeContext(out var piece);

            Assert.That(card.CanApply(context), Is.True);
            Assert.That(card.PreviewHealAmount(context), Is.EqualTo(0));
            Assert.That(card.HasNoEffect(context), Is.True);
        }

        [Test]
        public void 使う前に回復する量を問い合わせられる_上限で切られた量を返し体力は変えない()
        {
            var card = new HealCard("仮の回復", 1, DeckType.Bishop, 3);
            var context = MakeContext(out var piece);
            piece.Health.Damage(1);

            Assert.That(card.PreviewHealAmount(context), Is.EqualTo(1));
            Assert.That(card.HasNoEffect(context), Is.False);
            Assert.That(piece.Health.Current, Is.EqualTo(19));

            piece.Health.Damage(9);
            Assert.That(card.PreviewHealAmount(context), Is.EqualTo(3));
        }

        [Test]
        public void 戦闘不能の駒には回復する量が0()
        {
            var card = new HealCard("仮の回復", 1, DeckType.Bishop, 3);
            var context = MakeContext(out var piece);
            piece.Health.Damage(99);

            Assert.That(card.PreviewHealAmount(context), Is.EqualTo(0));
            Assert.That(card.HasNoEffect(context), Is.True);
        }

        /// <summary>使える条件だけを足した回復カード。Apply は HealCard で sealed なので上書きできない。</summary>
        private sealed class ConditionalHealCard : HealCard
        {
            public bool Allowed;

            public ConditionalHealCard() : base("条件つきの回復", 1, DeckType.Bishop, 3)
            {
            }

            public override bool CanApply(CardContext context) => base.CanApply(context) && Allowed;
        }

        [Test]
        public void 継承した回復カードは使える条件だけを足せ_効果は回復のまま()
        {
            var card = new ConditionalHealCard();
            var cards = MakeWithHand(card, 5, out var cost);
            var context = MakeContext(out var piece);
            piece.Health.Damage(5);

            Assert.That(CardActions.TryUse(cards, card, context), Is.EqualTo(PlayResult.CannotApply));
            Assert.That(piece.Health.Current, Is.EqualTo(15));
            Assert.That(cost.Remaining, Is.EqualTo(5));

            card.Allowed = true;
            Assert.That(card.PreviewHealAmount(context), Is.EqualTo(3));
            Assert.That(CardActions.TryUse(cards, card, context), Is.EqualTo(PlayResult.Success));
            Assert.That(piece.Health.Current, Is.EqualTo(18));
        }

        [Test]
        public void 問い合わせにnullを渡すと例外()
        {
            var card = new HealCard("仮の回復", 1, DeckType.Bishop, 3);

            Assert.Throws<ArgumentNullException>(() => card.PreviewHealAmount(null));
            Assert.Throws<ArgumentNullException>(() => card.HasNoEffect(null));
            Assert.Throws<ArgumentNullException>(() => card.CanApply(null));
        }
    }
}
