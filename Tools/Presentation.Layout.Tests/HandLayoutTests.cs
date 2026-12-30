using System;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>手札の並べ方 (<see cref="HandLayout"/>) のテスト (Issue #26、#22 のコメントの「画面下に縮めて並べ、乗せたカードは上に飛び出す」)</summary>
    public class HandLayoutTests
    {
        /// <summary>カードの幅 100、中心どうしの間隔 60 (重ねて縮める)、並べてよい幅 400、飛び出す高さ 40 の並べ方</summary>
        private static HandLayout Standard() => new HandLayout(100f, 60f, 400f, 40f);

        [Test]
        public void 位置_1枚は真ん中に置く()
        {
            Assert.That(Standard().GetX(0, 1), Is.EqualTo(0f));
        }

        [Test]
        public void 位置_枚数が少なければ決めた間隔で真ん中にそろえて並ぶ()
        {
            HandLayout layout = Standard();
            // 3 枚は間隔 60 で、真ん中のカードが 0 に来る
            Assert.That(layout.GetX(0, 3), Is.EqualTo(-60f));
            Assert.That(layout.GetX(1, 3), Is.EqualTo(0f));
            Assert.That(layout.GetX(2, 3), Is.EqualTo(60f));
        }

        [Test]
        public void 位置_偶数枚でも左右が対称になる()
        {
            HandLayout layout = Standard();
            Assert.That(layout.GetX(0, 2), Is.EqualTo(-30f));
            Assert.That(layout.GetX(1, 2), Is.EqualTo(30f));
        }

        [Test]
        public void 間隔_並べてよい幅に収まらないときは間隔を縮める()
        {
            HandLayout layout = Standard();
            // 7 枚を間隔 60 で並べると端から端まで 60 × 6 + 100 = 460 で 400 を超えるので、(400 - 100) / 6 = 50 に縮める
            Assert.That(layout.GetSpacing(7), Is.EqualTo(50f));
            Assert.That(layout.GetX(0, 7) - layout.CardWidth / 2f, Is.EqualTo(-200f));
            Assert.That(layout.GetX(6, 7) + layout.CardWidth / 2f, Is.EqualTo(200f));
        }

        [Test]
        public void 間隔_収まるときは決めた間隔のまま()
        {
            Assert.That(Standard().GetSpacing(5), Is.EqualTo(60f));
        }

        [Test]
        public void 高さ_マウスを乗せたカードだけが上に飛び出す()
        {
            HandLayout layout = Standard();
            Assert.That(layout.GetY(false), Is.EqualTo(0f));
            Assert.That(layout.GetY(true), Is.EqualTo(40f));
        }

        [Test]
        public void 落とす_手札の帯より上に落とせば使う()
        {
            // 帯の上の縁が 120 のとき (#26 のユーザーの判断: 帯より上ならどこでも使い、帯の中に戻せば取り消す)
            Assert.That(HandLayout.IsUseDrop(121f, 120f), Is.True);
            Assert.That(HandLayout.IsUseDrop(500f, 120f), Is.True);
        }

        [Test]
        public void 落とす_帯の中か縁ちょうどなら取り消す()
        {
            Assert.That(HandLayout.IsUseDrop(120f, 120f), Is.False);
            Assert.That(HandLayout.IsUseDrop(30f, 120f), Is.False);
            Assert.That(HandLayout.IsUseDrop(float.NaN, 120f), Is.False);
        }

        [Test]
        public void 落とす線_飛び出したカードの上の縁が帯より上ならその縁にする()
        {
            // 基準の高さ 30、飛び出し 40、カードの高さ 240 なら、飛び出したカードの上の縁は 30 + 40 + 120 = 190
            // 帯の上の縁 150 より上なので、飛び出したカードの上の部分をつかんで少し動かしただけでは使わないよう 190 を線にする
            Assert.That(Standard().GetRaisedTop(30f, 240f), Is.EqualTo(190f));
            Assert.That(Standard().GetUseLine(150f, 30f, 240f), Is.EqualTo(190f));
        }

        [Test]
        public void 落とす線_帯の上の縁のほうが高ければ帯の縁にする()
        {
            Assert.That(Standard().GetUseLine(300f, 30f, 240f), Is.EqualTo(300f));
        }

        [Test]
        public void 落とす線_飛び出したカードの上の縁ちょうどで離しても使わない()
        {
            HandLayout layout = Standard();
            float line = layout.GetUseLine(150f, 30f, 240f);
            Assert.That(HandLayout.IsUseDrop(line, line), Is.False);
            Assert.That(HandLayout.IsUseDrop(line + 1f, line), Is.True);
        }

        [Test]
        public void 使用ボタン_飛び出したカードの上の縁から隙間をあけた上に置く()
        {
            // 上の縁 190 から隙間 20、ボタンの高さ 64 の半分の 32 だけ上が、ボタンの中心
            Assert.That(Standard().GetUseButtonY(30f, 240f, 20f, 64f), Is.EqualTo(242f));
        }

        [Test]
        public void 位置_添え字が枚数の範囲外なら例外()
        {
            HandLayout layout = Standard();
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetX(3, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetX(-1, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.GetX(0, 0));
        }

        [Test]
        public void 作る_幅や間隔が正でないなら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HandLayout(0f, 60f, 400f, 40f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HandLayout(100f, 0f, 400f, 40f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HandLayout(100f, 60f, float.NaN, 40f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HandLayout(100f, 60f, 400f, -1f));
        }

        [Test]
        public void 作る_並べてよい幅がカード1枚より狭いなら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HandLayout(100f, 60f, 90f, 40f));
        }
    }
}
