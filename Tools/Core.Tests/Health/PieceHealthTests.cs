using System;
using Chess.Core.Config;
using Chess.Core.Health;
using NUnit.Framework;

namespace Chess.Core.Tests.Health
{
    public class PieceHealthTests
    {
        private static GameConfig Config(int hp = 5, bool overheal = false) => new GameConfig(5, 5, hp, 40, overheal);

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
        public void 体力が1なら戦闘不能ではない()
        {
            var h = new PieceHealth(Config(5));
            h.Damage(4);
            Assert.That(h.Current, Is.EqualTo(1));
            Assert.That(h.IsDefeated, Is.False);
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
        public void ちょうど最大体力まで回復できる()
        {
            var h = new PieceHealth(Config(5));
            h.Damage(1);
            h.Heal(1);
            Assert.That(h.Current, Is.EqualTo(5));
        }

        [Test]
        public void 超過不可の設定では最大体力を超えない()
        {
            var h = new PieceHealth(Config(5, overheal: false));
            h.Damage(1);
            h.Heal(10);
            Assert.That(h.Current, Is.EqualTo(5));
        }

        [Test]
        public void 超過可の設定では最大体力を超えて回復できる()
        {
            var h = new PieceHealth(Config(5, overheal: true));
            h.Heal(2);
            Assert.That(h.Current, Is.EqualTo(7));
        }

        [Test]
        public void 超過中に回復しても体力は減らない()
        {
            var h = new PieceHealth(Config(5, overheal: true));
            h.Heal(2);
            h.Heal(1);
            Assert.That(h.Current, Is.EqualTo(8));
        }

        [Test]
        public void 戦闘不能の駒は回復しても体力が0のまま()
        {
            foreach (var overheal in new[] { false, true })
            {
                var h = new PieceHealth(Config(5, overheal));
                h.Damage(5);
                h.Heal(3);
                Assert.That(h.Current, Is.EqualTo(0));
                Assert.That(h.IsDefeated, Is.True);
            }
        }

        [Test]
        public void 戦闘不能の駒はダメージを受けても体力が0のまま()
        {
            var h = new PieceHealth(Config(5));
            h.Damage(5);
            h.Damage(2);
            Assert.That(h.Current, Is.EqualTo(0));
        }

        [Test]
        public void 最低値_始めは最大体力()
        {
            var h = new PieceHealth(Config(5));
            Assert.That(h.Lowest, Is.EqualTo(5));
        }

        [Test]
        public void 最低値_ダメージで下がる()
        {
            var h = new PieceHealth(Config(5));
            h.Damage(2);
            h.Damage(1);
            Assert.That(h.Lowest, Is.EqualTo(2));
        }

        [Test]
        public void 最低値_回復しても記録は消えない()
        {
            var h = new PieceHealth(Config(5));
            h.Damage(4);
            h.Heal(3);
            Assert.That(h.Current, Is.EqualTo(4));
            Assert.That(h.Lowest, Is.EqualTo(1));
        }

        [Test]
        public void 最低値_回復のあとのダメージが記録より浅ければ記録は変わらない()
        {
            var h = new PieceHealth(Config(5));
            h.Damage(3);
            h.Heal(3);
            h.Damage(1);
            Assert.That(h.Lowest, Is.EqualTo(2));
        }

        [Test]
        public void 最低値_体力以上のダメージでは0()
        {
            var h = new PieceHealth(Config(5));
            h.Damage(99);
            Assert.That(h.Lowest, Is.EqualTo(0));
        }

        [Test]
        public void 最低値_最大体力を超えて回復しても始めの値のまま()
        {
            var h = new PieceHealth(Config(5, overheal: true));
            h.Heal(3);
            Assert.That(h.Lowest, Is.EqualTo(5));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void ダメージ量が0以下なら例外で体力は変わらない(int amount)
        {
            var h = new PieceHealth(Config());
            Assert.Throws<ArgumentOutOfRangeException>(() => h.Damage(amount));
            Assert.That(h.Current, Is.EqualTo(5));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void 回復量が0以下なら例外で体力は変わらない(int amount)
        {
            var h = new PieceHealth(Config());
            h.Damage(2);
            Assert.Throws<ArgumentOutOfRangeException>(() => h.Heal(amount));
            Assert.That(h.Current, Is.EqualTo(3));
        }
    }
}
