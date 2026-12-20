using System;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 視点の切り替えの、時間に対する位置と向きの計算 (Issue #41、docs/decisions/0014)。
    /// 切り替えている間だけ、表示側が毎フレーム <see cref="Evaluate"/> を呼ぶ。止まっているときは呼ばない。
    /// </summary>
    public static class CameraTransition
    {
        /// <summary>経過時間から、そのときの視点を求める。</summary>
        /// <param name="from">切り替えの始まりの視点。</param>
        /// <param name="to">切り替えの終わりの視点。</param>
        /// <param name="elapsed">始まってからの秒数。負なら始まりの視点。</param>
        /// <param name="duration">所要時間 (秒)。0 なら先の視点にすぐなる。</param>
        /// <returns>そのときの視点。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="duration"/> が負のとき。</exception>
        public static CameraPose Evaluate(CameraPose from, CameraPose to, float elapsed, float duration)
        {
            if (duration < 0f) throw new ArgumentOutOfRangeException(nameof(duration), duration, "所要時間は 0 以上にしてください。");
            if (duration == 0f) return to;
            float t = Math.Max(0f, Math.Min(1f, elapsed / duration));
            // smoothstep (3t^2 - 2t^3): 動き出しと止まるときがゆっくりで、滑らかに見える
            float eased = t * t * (3f - 2f * t);
            return CameraPose.Lerp(from, to, eased);
        }

        /// <summary>切り替えが終わったか。</summary>
        /// <param name="elapsed">始まってからの秒数。</param>
        /// <param name="duration">所要時間 (秒)。</param>
        /// <returns>所要時間に達していれば true。</returns>
        public static bool IsFinished(float elapsed, float duration)
        {
            return elapsed >= duration;
        }
    }
}
