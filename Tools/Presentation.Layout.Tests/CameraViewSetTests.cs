using System;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    public class CameraViewSetTests
    {
        [Test]
        public void ForBoard_斜め見下ろしは盤の手前から中心を見る()
        {
            CameraViewSet set = CameraViewSet.ForBoard(BoardLayout.Standard, 8, 8);
            CameraPose pose = set.Get(CameraViewKind.Oblique);
            Assert.That(pose.X, Is.EqualTo(4.375f).Within(1e-4f));
            Assert.That(pose.Z, Is.LessThan(0f));
            Assert.That(pose.Pitch, Is.InRange(20f, 70f));
        }

        [Test]
        public void ForBoard_真上は盤の中心の真上から真下を見る()
        {
            CameraViewSet set = CameraViewSet.ForBoard(BoardLayout.Standard, 8, 8);
            CameraPose pose = set.Get(CameraViewKind.TopDown);
            Assert.That(pose.X, Is.EqualTo(4.375f).Within(1e-4f));
            Assert.That(pose.Z, Is.EqualTo(4.375f).Within(1e-4f));
            Assert.That(pose.Pitch, Is.EqualTo(90f));
            Assert.That(pose.Y, Is.GreaterThan(0f));
        }

        [Test]
        public void ForBoard_斜め見下ろしは盤の中心に視線が届く()
        {
            // 視線が盤の面 (Y=0) と交わるのは盤の中心 (Z 方向) になる
            CameraPose pose = CameraViewSet.ForBoard(BoardLayout.Standard, 8, 8).Get(CameraViewKind.Oblique);
            double pitch = pose.Pitch * Math.PI / 180.0;
            double hitZ = pose.Z + pose.Y / Math.Tan(pitch);
            Assert.That(hitZ, Is.EqualTo(4.375).Within(0.3));
        }
    }
}
