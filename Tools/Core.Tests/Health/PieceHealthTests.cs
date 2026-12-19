using System;
using Chess.Core.Config;
using Chess.Core.Health;
using NUnit.Framework;

namespace Chess.Core.Tests.Health
{
    public class PieceHealthTests
    {
        private static GameConfig Config(int hp = 5) => new GameConfig(5, 5, hp, 40);

        [Test]
        public void 最大体力で始まる()
        {
            var h = new PieceHealth(Config(5));
            Assert.That(h.Current, Is.EqualTo(5));
            Assert.That(h.Max, Is.EqualTo(5));
            Assert.That(h.IsDefeated, Is.False);
        }

        [Test]
        public void ダメージで体力が減る()
        {
            var h = new PieceHealth(Config(5));
            h.Damage(2);
            Assert.That(h.Current, Is.EqualTo(3));
        }

        [Test]
        public void 体力以上のダメージでも0より小さくならない()
        {
            var h = new PieceHealth(Config(5));
            h.Damage(99);
            Assert.That(h.Current, Is.EqualTo(0));
        }

        [Test]
        public void 体力が0になると戦闘不能()
        {
            var h = new PieceHealth(Config(5));
            h.Damage(5);
            Assert.That(h.IsDefeated, Is.True);
        }

        [Test]
        public void 回復すると体力が増える()
        {
            var h = new PieceHealth(Config(5));
            h.Damage(4);
            h.Heal(2);
            Assert.That(h.Current, Is.EqualTo(3));
        }

        [Test]
        public void 回復は既定で最大体力を超えない()
        {
            var h = new PieceHealth(Config(5));
            h.Damage(1);
            h.Heal(10);
            Assert.That(h.Current, Is.EqualTo(5));
        }

        [Test]
        public void 超過を許可すると最大体力を超えて回復できる()
        {
            var h = new PieceHealth(Config(5));
            h.Heal(2, allowOverheal: true);
            Assert.That(h.Current, Is.EqualTo(7));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void ダメージ量が0以下なら例外(int amount)
        {
            var h = new PieceHealth(Config());
            Assert.Throws<ArgumentOutOfRangeException>(() => h.Damage(amount));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void 回復量が0以下なら例外(int amount)
        {
            var h = new PieceHealth(Config());
            Assert.Throws<ArgumentOutOfRangeException>(() => h.Heal(amount));
        }
    }
}
