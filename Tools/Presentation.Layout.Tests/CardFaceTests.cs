using System;
using Chess.Core.Cards;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>手札のカードに出す文字 (<see cref="CardFace"/>) のテスト (Issue #26 の「名前・コスト・種類がわかる形で表示」)</summary>
    public class CardFaceTests
    {
        [Test]
        public void 文字_名前とコストと種類がカードの値から作られる()
        {
            CardFace face = CardFace.From(CardCatalog.Get(CardCatalog.CommonVillageWell));
            Assert.That(face.Name, Is.EqualTo("村の井戸"));
            Assert.That(face.CostText, Is.EqualTo("1"));
            Assert.That(face.KindText, Is.EqualTo("回復"));
        }

        [Test]
        public void 種類_仕様の種類の名前で出す()
        {
            Assert.That(CardFace.KindLabel(CardKind.Attack), Is.EqualTo("攻撃"));
            Assert.That(CardFace.KindLabel(CardKind.MoveSupport), Is.EqualTo("移動補助"));
            Assert.That(CardFace.KindLabel(CardKind.Heal), Is.EqualTo("回復"));
            Assert.That(CardFace.KindLabel(CardKind.Special), Is.EqualTo("特殊"));
        }

        [Test]
        public void 種類_定義されていない値は例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CardFace.KindLabel((CardKind)99));
        }

        [Test]
        public void 文字_コスト0のカードも0と出す()
        {
            Assert.That(CardFace.From(CardCatalog.Get(CardCatalog.RookBeacon)).CostText, Is.EqualTo("0"));
        }

        [Test]
        public void 文字_カタログのどのカードでも名前と種類が空にならない()
        {
            foreach (string id in CardCatalog.Ids)
            {
                CardFace face = CardFace.From(CardCatalog.Get(id));
                Assert.That(face.Name, Is.Not.Empty, id);
                Assert.That(face.KindText, Is.Not.Empty, id);
            }
        }

        [Test]
        public void 文字_カードがnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => CardFace.From(null));
        }
    }
}
