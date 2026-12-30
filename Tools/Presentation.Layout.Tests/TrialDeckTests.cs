using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>開発用の仮の山札 (<see cref="TrialDeck"/>) のテスト (Issue #26 のユーザーの判断: 駒のデッキタイプと共通のカードを 3 枚ずつ、30 枚まで)</summary>
    public class TrialDeckTests
    {
        /// <summary>その駒のデッキで使える、カタログのカードの種類の数</summary>
        private static int UsableKinds(PieceKind kind) =>
            CardCatalog.Ids.Select(CardCatalog.Get).Count(card => card.DeckType.IsUsableBy(kind));

        [Test]
        public void 組む_どの駒でも駒のデッキタイプか共通のカードだけが入る()
        {
            foreach (PieceKind kind in Enum.GetValues(typeof(PieceKind)))
            {
                foreach (Card card in TrialDeck.Create(kind, GameConfig.Standard))
                {
                    Assert.That(card.DeckType.IsUsableBy(kind), Is.True, $"{kind}: {card}");
                }
            }
        }

        [Test]
        public void 組む_同じカードは上限の3枚までで枚数はデッキの枚数まで()
        {
            GameConfig config = GameConfig.Standard;
            foreach (PieceKind kind in Enum.GetValues(typeof(PieceKind)))
            {
                List<Card> deck = TrialDeck.Create(kind, config);
                Assert.That(deck.Count, Is.EqualTo(Math.Min(config.DeckSize, UsableKinds(kind) * config.MaxCopiesPerCard)), kind.ToString());
                Assert.That(deck.GroupBy(card => card).All(group => group.Count() <= config.MaxCopiesPerCard), Is.True, kind.ToString());
            }
        }

        [Test]
        public void 組む_種類が足りる駒はデッキの決まりを満たす()
        {
            GameConfig config = GameConfig.Standard;
            foreach (PieceKind kind in Enum.GetValues(typeof(PieceKind)))
            {
                if (UsableKinds(kind) * config.MaxCopiesPerCard < config.DeckSize) continue;
                Assert.That(DeckRules.IsValid(TrialDeck.Create(kind, config), config), Is.True, kind.ToString());
            }
        }

        [Test]
        public void 組む_駒のデッキタイプのカードが入る()
        {
            List<Card> deck = TrialDeck.Create(PieceKind.Knight, GameConfig.Standard);
            Assert.That(deck, Does.Contain(CardCatalog.Get(CardCatalog.KnightJoust)));
        }

        [Test]
        public void 組む_同じ駒なら同じ並びになる()
        {
            Assert.That(TrialDeck.Create(PieceKind.Rook, GameConfig.Standard),
                Is.EqualTo(TrialDeck.Create(PieceKind.Rook, GameConfig.Standard)));
        }

        [Test]
        public void 組む_設定がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => TrialDeck.Create(PieceKind.Pawn, null));
        }
    }
}
