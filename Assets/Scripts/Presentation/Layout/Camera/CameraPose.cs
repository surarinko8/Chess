using System;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// カメラの位置と向き。Unity の型を使わずに補間の計算をテストするための値 (docs/decisions/0010、0014)。
    /// 向きは X 軸まわりの角度 (Pitch、下向きが正) と Y 軸まわりの角度 (Yaw) で持つ。回転は2つの角度だけなので、補間は角度の線形補間で足りる (Yaw は近いほうの回りを選ぶ)。
    /// </summary>
    public readonly struct CameraPose : IEquatable<CameraPose>
    {
        /// <summary>カメラの位置 X。</summary>
        public float X { get; }

        /// <summary>カメラの位置 Y (高さ)。</summary>
        public float Y { get; }

        /// <summary>カメラの位置 Z。</summary>
        public float Z { get; }

        /// <summary>下を向く角度 (度)。0 で水平、90 で真下。</summary>
        public float Pitch { get; }

        /// <summary>水平に回す角度 (度)。0 で +Z 方向。</summary>
        public float Yaw { get; }

        /// <summary>位置と向きを指定して作る。</summary>
        /// <param name="x">位置 X。</param>
        /// <param name="y">位置 Y。</param>
        /// <param name="z">位置 Z。</param>
        /// <param name="pitch">下を向く角度 (度)。</param>
        /// <param name="yaw">水平に回す角度 (度)。</param>
        public CameraPose(float x, float y, float z, float pitch, float yaw)
        {
            X = x;
            Y = y;
            Z = z;
            Pitch = pitch;
            Yaw = yaw;
        }

        /// <summary>
        /// 盤の中心 (鉛直な軸) のまわりに半周 (180 度) 回した視点を返す。反対側の人 (2P) から同じように見るために使う (Issue #145)。
        /// 高さと下を向く角度は変わらず、位置は中心について点対称になり、Yaw は 180 度足す。
        /// </summary>
        /// <param name="centerX">回す軸の位置 X。</param>
        /// <param name="centerZ">回す軸の位置 Z。</param>
        /// <returns>回した視点。</returns>
        public CameraPose RotatedHalfTurn(float centerX, float centerZ)
        {
            float yaw = Yaw + 180f;
            if (yaw >= 360f) yaw -= 360f;
            return new CameraPose(2f * centerX - X, Y, 2f * centerZ - Z, Pitch, yaw);
        }

        /// <summary>2つの視点のあいだを線形に補間する。</summary>
        /// <param name="from">t = 0 の視点。</param>
        /// <param name="to">t = 1 の視点。</param>
        /// <param name="t">0 から 1 の割合 (範囲外は丸める)。</param>
        /// <returns>補間した視点。</returns>
        public static CameraPose Lerp(CameraPose from, CameraPose to, float t)
        {
            if (t <= 0f) return from;
            if (t >= 1f) return to;
            // Yaw は 360 度で一周するので、差を -180 から 180 度にして近いほうの回りで補間する
            float yawDelta = to.Yaw - from.Yaw;
            yawDelta -= (float)Math.Floor((yawDelta + 180f) / 360f) * 360f;
            return new CameraPose(
                from.X + (to.X - from.X) * t,
                from.Y + (to.Y - from.Y) * t,
                from.Z + (to.Z - from.Z) * t,
                from.Pitch + (to.Pitch - from.Pitch) * t,
                from.Yaw + yawDelta * t);
        }

        /// <summary>同じ位置と向きか。</summary>
        /// <param name="other">比べる視点。</param>
        /// <returns>すべて等しければ true。</returns>
        public bool Equals(CameraPose other)
        {
            return X == other.X && Y == other.Y && Z == other.Z && Pitch == other.Pitch && Yaw == other.Yaw;
        }

        /// <summary>同じ位置と向きか。</summary>
        /// <param name="obj">比べるもの。</param>
        /// <returns>同じ視点なら true。</returns>
        public override bool Equals(object obj)
        {
            return obj is CameraPose other && Equals(other);
        }

        /// <summary>ハッシュ値。</summary>
        /// <returns>ハッシュ値。</returns>
        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y, Z, Pitch, Yaw);
        }

        /// <summary>デバッグ用の文字列。</summary>
        /// <returns>位置と向き。</returns>
        public override string ToString()
        {
            return $"({X}, {Y}, {Z}) pitch={Pitch} yaw={Yaw}";
        }
    }
}
