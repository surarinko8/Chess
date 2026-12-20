using System;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    public class CameraTransitionTests
    {
        private static readonly CameraPose From = new CameraPose(0f, 10f, -10f, 40f, 0f);
        private static readonly CameraPose To = new CameraPose(4f, 20f, 4f, 90f, 10f);

        [Test]
        public void Evaluate_開始時は元の視点()
        {
            Assert.That(CameraTransition.Evaluate(From, To, 0f, 1f), Is.EqualTo(From));
        }

        [Test]
        public void Evaluate_終了時は先の視点()
        {
            Assert.That(CameraTransition.Evaluate(From, To, 1f, 1f), Is.EqualTo(To));
        }

        [Test]
        public void Evaluate_所要時間を超えても先の視点で止まる()
        {
            Assert.That(CameraTransition.Evaluate(From, To, 5f, 1f), Is.EqualTo(To));
        }

        [Test]
        public void Evaluate_途中は元と先のあいだにあり_半分の時間で中間()
        {
            CameraPose mid = CameraTransition.Evaluate(From, To, 0.5f, 1f);
            Assert.That(mid.Y, Is.EqualTo(15f).Within(1e-4f));
            Assert.That(mid.Pitch, Is.EqualTo(65f).Within(1e-4f));
            Assert.That(mid.Yaw, Is.EqualTo(5f).Within(1e-4f));
        }

        [Test]
        public void Evaluate_イージングで始まりと終わりはゆっくり()
        {
            // 時間の 10% では、直線の補間 (10%) より進みが小さい。90% では直線より進んでいる
            float early = CameraTransition.Evaluate(From, To, 0.1f, 1f).Y - From.Y;
            float late = CameraTransition.Evaluate(From, To, 0.9f, 1f).Y - From.Y;
            Assert.That(early, Is.LessThan(1f));
            Assert.That(late, Is.GreaterThan(9f));
        }

        [Test]
        public void Evaluate_時間とともに単調に進む()
        {
            float previous = float.MinValue;
            for (int i = 0; i <= 20; i++)
            {
                float y = CameraTransition.Evaluate(From, To, i / 20f, 1f).Y;
                Assert.That(y, Is.GreaterThanOrEqualTo(previous));
                previous = y;
            }
        }

        [Test]
        public void Evaluate_所要時間が0なら先の視点になる()
        {
            Assert.That(CameraTransition.Evaluate(From, To, 0f, 0f), Is.EqualTo(To));
        }

        [Test]
        public void Evaluate_負の経過時間は元の視点()
        {
            Assert.That(CameraTransition.Evaluate(From, To, -1f, 1f), Is.EqualTo(From));
        }

        [Test]
        public void Evaluate_所要時間が負なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraTransition.Evaluate(From, To, 0f, -1f));
        }

        [Test]
        public void IsFinished_所要時間に達したら終わり()
        {
            Assert.That(CameraTransition.IsFinished(0.9f, 1f), Is.False);
            Assert.That(CameraTransition.IsFinished(1f, 1f), Is.True);
        }
    }
}
