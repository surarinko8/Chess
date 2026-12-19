using System;
using Chess.Core.Config;
using NUnit.Framework;

namespace Chess.Core.Tests.Config
{
    public class GameConfigTests
    {
        [Test]
        public void Standard_決定済みの標準値になる()
        {
            var config = GameConfig.Standard;

            Assert.That(config.BoardWidth, Is.EqualTo(8));
            Assert.That(config.BoardHeight, Is.EqualTo(8));
            Assert.That(config.MaxHealth, Is.EqualTo(20));
            Assert.That(config.DrawTurnLimit, Is.EqualTo(15));
            Assert.That(config.AllowOverheal, Is.False);
        }

        [Test]
        public void 指定した値を保持する()
        {
            var config = new GameConfig(boardWidth: 5, boardHeight: 6, maxHealth: 3, drawTurnLimit: 40, allowOverheal: true);

            Assert.That(config.BoardWidth, Is.EqualTo(5));
            Assert.That(config.BoardHeight, Is.EqualTo(6));
            Assert.That(config.MaxHealth, Is.EqualTo(3));
            Assert.That(config.DrawTurnLimit, Is.EqualTo(40));
            Assert.That(config.AllowOverheal, Is.True);
        }

        [TestCase(0, 1, 1, 1, "boardWidth")]
        [TestCase(-1, 1, 1, 1, "boardWidth")]
        [TestCase(1, 0, 1, 1, "boardHeight")]
        [TestCase(1, -1, 1, 1, "boardHeight")]
        [TestCase(1, 1, 0, 1, "maxHealth")]
        [TestCase(1, 1, -1, 1, "maxHealth")]
        [TestCase(1, 1, 1, 0, "drawTurnLimit")]
        [TestCase(1, 1, 1, -1, "drawTurnLimit")]
        public void ゼロ以下の値は例外になり不正な項目名がわかる(int w, int h, int hp, int turns, string name)
        {
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new GameConfig(w, h, hp, turns, false));

            Assert.That(ex.ParamName, Is.EqualTo(name));
            Assert.That(ex.Message, Does.Contain(name));
        }
    }
}
