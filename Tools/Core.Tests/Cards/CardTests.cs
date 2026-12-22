using System;
using Chess.Core.Cards;
using Chess.Core.Pieces;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    public class CardTests
    {
        /// <summary>基底を継承した仮のカード。各駒の具体的なカードは #13 で決める。</summary>
        private sealed class TestCard : Card
        {
            public TestCard(string name, CardKind kind, int cost, DeckType deckType)
                : base(name, kind, cost, deckType)
            {
            }

            public override bool CanApply(CardContext context) => true;

            protected override void Apply(CardContext context)
            {
            }
        }

        /// <summary>種類ごとの中間クラスが種類を決めることを確かめるための仮のカード。</summary>
        private sealed class TestAttack : AttackCard
        {
            public TestAttack() : base("仮の攻撃", 1, DeckType.Rook)
            {
            }

            public override bool CanApply(CardContext context) => true;

            protected override void Apply(CardContext context)
            {
            }
        }

        /// <summary>移動補助の仮のカード。</summary>
        private sealed class TestMoveSupport : MoveSupportCard
        {
            public TestMoveSupport() : base("仮の移動補助", 1, DeckType.Knight)
            {
            }

            public override bool CanApply(CardContext context) => true;

            protected override void Apply(CardContext context)
            {
            }
        }

        /// <summary>特殊の仮のカード。</summary>
        private sealed class TestSpecial : SpecialCard
        {
            public TestSpecial() : base("仮の特殊", 1, DeckType.Queen)
            {
            }

            public override bool CanApply(CardContext context) => true;

            protected override void Apply(CardContext context)
            {
            }
        }

        [Test]
        public void 種類ごとの中間クラスが種類を決める()
        {
            Assert.That(new TestAttack().Kind, Is.EqualTo(CardKind.Attack));
            Assert.That(new TestMoveSupport().Kind, Is.EqualTo(CardKind.MoveSupport));
            Assert.That(new TestSpecial().Kind, Is.EqualTo(CardKind.Special));
            Assert.That(new HealCard("仮の回復", 1, DeckType.Bishop, 3).Kind, Is.EqualTo(CardKind.Heal));
        }

        [Test]
        public void カードは名前_種類_コスト_デッキタイプを持つ()
        {
            Card card = new TestCard("仮の回復", CardKind.Heal, 2, DeckType.Bishop);

            Assert.That(card.Name, Is.EqualTo("仮の回復"));
            Assert.That(card.Kind, Is.EqualTo(CardKind.Heal));
            Assert.That(card.Cost, Is.EqualTo(2));
            Assert.That(card.DeckType, Is.EqualTo(DeckType.Bishop));
        }

        [Test]
        public void コスト0のカードを作れる()
        {
            var card = new TestCard("仮", CardKind.Special, 0, DeckType.Common);

            Assert.That(card.Cost, Is.EqualTo(0));
        }

        [Test]
        public void 負のコストは例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TestCard("仮", CardKind.Attack, -1, DeckType.Common));
        }

        [Test]
        public void 名前がnullか空なら例外()
        {
            Assert.Throws<ArgumentNullException>(() => new TestCard(null, CardKind.Attack, 1, DeckType.Common));
            Assert.Throws<ArgumentException>(() => new TestCard("", CardKind.Attack, 1, DeckType.Common));
            Assert.Throws<ArgumentException>(() => new TestCard("  ", CardKind.Attack, 1, DeckType.Common));
        }

        [Test]
        public void 定義されていない種類かデッキタイプは例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TestCard("仮", (CardKind)99, 1, DeckType.Common));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TestCard("仮", CardKind.Attack, 1, (DeckType)99));
        }

        [Test]
        public void 種類は攻撃_移動補助_回復_特殊の4つ()
        {
            var expected = new[] { CardKind.Attack, CardKind.MoveSupport, CardKind.Heal, CardKind.Special };

            Assert.That(Enum.GetValues(typeof(CardKind)), Is.EqualTo(expected));
        }

        [Test]
        public void デッキタイプは各駒と共通の7つ()
        {
            var expected = new[]
            {
                DeckType.Pawn, DeckType.Knight, DeckType.Bishop, DeckType.Rook, DeckType.Queen, DeckType.King, DeckType.Common,
            };

            Assert.That(Enum.GetValues(typeof(DeckType)), Is.EqualTo(expected));
        }

        [TestCase(PieceKind.Pawn, DeckType.Pawn)]
        [TestCase(PieceKind.Knight, DeckType.Knight)]
        [TestCase(PieceKind.Bishop, DeckType.Bishop)]
        [TestCase(PieceKind.Rook, DeckType.Rook)]
        [TestCase(PieceKind.Queen, DeckType.Queen)]
        [TestCase(PieceKind.King, DeckType.King)]
        public void 駒の種類からその駒のデッキタイプが決まる(PieceKind piece, DeckType expected)
        {
            Assert.That(piece.ToDeckType(), Is.EqualTo(expected));
        }

        [Test]
        public void 共通のデッキタイプはどの駒のデッキでも使える()
        {
            foreach (PieceKind piece in Enum.GetValues(typeof(PieceKind)))
            {
                Assert.That(DeckType.Common.IsUsableBy(piece), Is.True, piece.ToString());
            }
        }

        [Test]
        public void 駒のデッキタイプはその駒のデッキでだけ使える()
        {
            foreach (PieceKind piece in Enum.GetValues(typeof(PieceKind)))
            {
                Assert.That(DeckType.Bishop.IsUsableBy(piece), Is.EqualTo(piece == PieceKind.Bishop), piece.ToString());
            }
        }

        [Test]
        public void 定義されていない駒の種類はデッキタイプにできず例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ((PieceKind)99).ToDeckType());
        }
    }
}
