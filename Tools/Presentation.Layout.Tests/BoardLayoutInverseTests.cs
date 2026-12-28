using Chess.Core.Board;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>クリックした位置 (盤のローカル座標の X, Z) からマスを求める逆変換のテスト (Issue #25)</summary>
    public class BoardLayoutInverseTests
    {
        private static readonly BoardLayout Layout = BoardLayout.Standard; // 1マス 1.25

        [TestCase(0, 0)]
        [TestCase(3, 5)]
        [TestCase(7, 7)]
        public void TryGetSquareAt_マスの中心はそのマスになる(int x, int y)
        {
            var center = Layout.GetSquareCenter(new BoardPosition(x, y));

            bool found = Layout.TryGetSquareAt(center.X, center.Z, 8, 8, out BoardPosition position);

            Assert.That(found, Is.True);
            Assert.That(position, Is.EqualTo(new BoardPosition(x, y)));
        }

        [Test]
        public void TryGetSquareAt_マスの縁の内側は同じマスになる()
        {
            // マス (2, 3) の中心は (2.5, 3.75)、縁は ±0.625
            Assert.That(Layout.TryGetSquareAt(2.5f - 0.62f, 3.75f + 0.62f, 8, 8, out var p), Is.True);
            Assert.That(p, Is.EqualTo(new BoardPosition(2, 3)));
            Assert.That(Layout.TryGetSquareAt(2.5f + 0.62f, 3.75f - 0.62f, 8, 8, out p), Is.True);
            Assert.That(p, Is.EqualTo(new BoardPosition(2, 3)));
        }

        [Test]
        public void TryGetSquareAt_マスの境界は大きい側のマスに入る()
        {
            // 列 0 と列 1 の境界は X = 0.625 で、境界はちょうど1つのマスに属する (どちらでもない・両方、にならない)
            Assert.That(Layout.TryGetSquareAt(0.625f, 0f, 8, 8, out var p), Is.True);
            Assert.That(p, Is.EqualTo(new BoardPosition(1, 0)));
            Assert.That(Layout.TryGetSquareAt(0f, 0.625f, 8, 8, out p), Is.True);
            Assert.That(p, Is.EqualTo(new BoardPosition(0, 1)));
        }

        [Test]
        public void TryGetSquareAt_盤の外周の外側は見つからない()
        {
            // 列 7 の外側の縁は 8.75 + 0.625 = 9.375、原点側の縁は -0.625
            Assert.That(Layout.TryGetSquareAt(9.375f, 0f, 8, 8, out _), Is.False);
            Assert.That(Layout.TryGetSquareAt(0f, 9.375f, 8, 8, out _), Is.False);
            Assert.That(Layout.TryGetSquareAt(-0.63f, 0f, 8, 8, out _), Is.False);
            Assert.That(Layout.TryGetSquareAt(0f, -0.63f, 8, 8, out _), Is.False);
        }

        [Test]
        public void TryGetSquareAt_盤の端のマスの縁の内側は見つかる()
        {
            Assert.That(Layout.TryGetSquareAt(-0.62f, -0.62f, 8, 8, out var p), Is.True);
            Assert.That(p, Is.EqualTo(new BoardPosition(0, 0)));
            Assert.That(Layout.TryGetSquareAt(9.37f, 9.37f, 8, 8, out p), Is.True);
            Assert.That(p, Is.EqualTo(new BoardPosition(7, 7)));
        }

        [Test]
        public void TryGetSquareAt_盤の広さは引数で決まり正方形でなくてもよい()
        {
            // 幅 4、高さ 2 の盤で、列 3・行 1 が最後のマス
            Assert.That(Layout.TryGetSquareAt(3 * 1.25f, 1 * 1.25f, 4, 2, out var p), Is.True);
            Assert.That(p, Is.EqualTo(new BoardPosition(3, 1)));
            Assert.That(Layout.TryGetSquareAt(4 * 1.25f, 0f, 4, 2, out _), Is.False);
            Assert.That(Layout.TryGetSquareAt(0f, 2 * 1.25f, 4, 2, out _), Is.False);
        }

        [Test]
        public void TryGetSquareAt_1マスの大きさを変えても対応する()
        {
            var layout = new BoardLayout(2f);

            Assert.That(layout.TryGetSquareAt(5.9f, 2.1f, 8, 8, out var p), Is.True);
            Assert.That(p, Is.EqualTo(new BoardPosition(3, 1)));
        }

        [Test]
        public void TryGetSquareAt_NaNと無限大は見つからない()
        {
            Assert.That(Layout.TryGetSquareAt(float.NaN, 0f, 8, 8, out _), Is.False);
            Assert.That(Layout.TryGetSquareAt(0f, float.NaN, 8, 8, out _), Is.False);
            Assert.That(Layout.TryGetSquareAt(float.PositiveInfinity, 0f, 8, 8, out _), Is.False);
            Assert.That(Layout.TryGetSquareAt(0f, float.NegativeInfinity, 8, 8, out _), Is.False);
        }

        [Test]
        public void TryGetSquareAt_非常に大きな値でも例外にならず見つからない()
        {
            Assert.That(Layout.TryGetSquareAt(float.MaxValue, 0f, 8, 8, out _), Is.False);
            Assert.That(Layout.TryGetSquareAt(0f, float.MinValue, 8, 8, out _), Is.False);
        }

        [Test]
        public void TryGetSquareAt_盤の広さが0以下なら見つからない()
        {
            Assert.That(Layout.TryGetSquareAt(0f, 0f, 0, 8, out _), Is.False);
            Assert.That(Layout.TryGetSquareAt(0f, 0f, 8, -1, out _), Is.False);
        }

        [Test]
        public void TryGetSquareAt_すべてのマスの中心から元のマスに戻る()
        {
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    var center = Layout.GetSquareCenter(new BoardPosition(x, y));
                    Assert.That(Layout.TryGetSquareAt(center.X, center.Z, 8, 8, out var p), Is.True);
                    Assert.That(p, Is.EqualTo(new BoardPosition(x, y)));
                }
            }
        }
    }
}
