using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    public class ViewpointTests
    {
        [Test]
        public void IsAlternating_設定がオンでも開発用の環境でなければ無効()
        {
            Assert.That(ViewpointRule.IsAlternating(true, false), Is.False);
        }

        [Test]
        public void IsAlternating_開発用の環境でも設定がオフなら無効()
        {
            Assert.That(ViewpointRule.IsAlternating(false, true), Is.False);
        }

        [Test]
        public void IsAlternating_設定がオンで開発用の環境なら有効()
        {
            Assert.That(ViewpointRule.IsAlternating(true, true), Is.True);
        }

        [TestCase(PlayerSide.Player1, PlayerSide.Player1)]
        [TestCase(PlayerSide.Player2, PlayerSide.Player2)]
        public void ViewerFor_交互操作では操作する人のカメラ(PlayerSide active, PlayerSide expected)
        {
            Assert.That(ViewpointRule.ViewerFor(true, active), Is.EqualTo(expected));
        }

        [TestCase(PlayerSide.Player1)]
        [TestCase(PlayerSide.Player2)]
        public void ViewerFor_交互操作でなければ手番に関係なく1Pの視点(PlayerSide active)
        {
            Assert.That(ViewpointRule.ViewerFor(false, active), Is.EqualTo(PlayerSide.Player1));
        }

        [Test]
        public void ForBoard_1Pの視点は引数なしと同じ()
        {
            CameraViewSet plain = CameraViewSet.ForBoard(BoardLayout.Standard, 8, 8);
            CameraViewSet p1 = CameraViewSet.ForBoard(BoardLayout.Standard, 8, 8, PlayerSide.Player1);
            Assert.That(p1.Get(CameraViewKind.Oblique), Is.EqualTo(plain.Get(CameraViewKind.Oblique)));
            Assert.That(p1.Get(CameraViewKind.TopDown), Is.EqualTo(plain.Get(CameraViewKind.TopDown)));
        }

        [Test]
        public void ForBoard_2Pの斜めは盤の反対側から中心を見る()
        {
            CameraViewSet p1 = CameraViewSet.ForBoard(BoardLayout.Standard, 8, 8, PlayerSide.Player1);
            CameraViewSet p2 = CameraViewSet.ForBoard(BoardLayout.Standard, 8, 8, PlayerSide.Player2);
            CameraPose a = p1.Get(CameraViewKind.Oblique);
            CameraPose b = p2.Get(CameraViewKind.Oblique);
            // 盤の中心 (4.375, 4.375) をはさんで点対称の位置にあり、同じ高さ・同じ角度で、反対を向く
            Assert.That(b.X, Is.EqualTo(2 * 4.375f - a.X).Within(1e-4f));
            Assert.That(b.Z, Is.EqualTo(2 * 4.375f - a.Z).Within(1e-4f));
            Assert.That(b.Z, Is.GreaterThan(8 * 1.25f));
            Assert.That(b.Y, Is.EqualTo(a.Y));
            Assert.That(b.Pitch, Is.EqualTo(a.Pitch));
            Assert.That(b.Yaw, Is.EqualTo(180f).Within(1e-4f));
        }

        [Test]
        public void ForBoard_2Pの真上は同じ位置で向きだけ反対()
        {
            CameraViewSet p2 = CameraViewSet.ForBoard(BoardLayout.Standard, 8, 8, PlayerSide.Player2);
            CameraPose pose = p2.Get(CameraViewKind.TopDown);
            Assert.That(pose.X, Is.EqualTo(4.375f).Within(1e-4f));
            Assert.That(pose.Z, Is.EqualTo(4.375f).Within(1e-4f));
            Assert.That(pose.Pitch, Is.EqualTo(90f));
            Assert.That(pose.Yaw, Is.EqualTo(180f).Within(1e-4f));
        }

        [Test]
        public void RotatedHalfTurn_Yawは360度で折り返す()
        {
            CameraPose pose = new CameraPose(0f, 1f, 0f, 30f, 200f);
            Assert.That(pose.RotatedHalfTurn(0f, 0f).Yaw, Is.EqualTo(20f).Within(1e-4f));
        }

        [Test]
        public void ForBoard_縦横が違う盤でも2Pは盤の中心について点対称()
        {
            // 8 x 6 の盤の中心は (4.375, 3.125)。X と Z の中心を取り違えると点対称にならない
            CameraViewSet p1 = CameraViewSet.ForBoard(BoardLayout.Standard, 8, 6, PlayerSide.Player1);
            CameraViewSet p2 = CameraViewSet.ForBoard(BoardLayout.Standard, 8, 6, PlayerSide.Player2);
            foreach (CameraViewKind kind in new[] { CameraViewKind.Oblique, CameraViewKind.TopDown })
            {
                CameraPose a = p1.Get(kind);
                CameraPose b = p2.Get(kind);
                Assert.That(b.X, Is.EqualTo(2 * 4.375f - a.X).Within(1e-4f));
                Assert.That(b.Z, Is.EqualTo(2 * 3.125f - a.Z).Within(1e-4f));
            }
        }
    }
}
