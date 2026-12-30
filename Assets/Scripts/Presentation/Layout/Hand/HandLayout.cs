using System;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 手札のカードを画面下に並べるときの位置の計算 (Issue #26、#22 のコメントの「画面下で縮められている手札の 1 枚をフォーカスすると上に出る」)
    /// カードは中心どうしの間隔をカードの幅より狭くして重ね (縮めて並べ)、並べてよい幅に収まらないときはさらに間隔を詰める
    /// 位置は手札の並びの中心を 0 とした横の位置と、並びの基準からの高さで返す 単位は Canvas の単位で、値は表示側 (HandView) から渡す
    /// 幅や間隔は仕様で決まっていない見た目の値なので、定数にせず作るときに受け取る (#99 で見た目が決まったら差し替える)
    /// UnityEngine を使わないので、Tools/Presentation.Layout.Tests で Unity を起動せずにテストできる (docs/decisions/0010)
    /// </summary>
    public sealed class HandLayout
    {
        /// <summary>カード 1 枚の幅</summary>
        public float CardWidth { get; }

        /// <summary>並べてよい幅に収まるときの、隣のカードの中心どうしの間隔 カードの幅より狭ければ重なる</summary>
        public float PreferredSpacing { get; }

        /// <summary>手札を並べてよい幅 左端のカードの左の縁から右端のカードの右の縁まで</summary>
        public float MaxWidth { get; }

        /// <summary>マウスを乗せたカードが上に飛び出す高さ</summary>
        public float HoverRaise { get; }

        /// <summary>見た目の値を指定して作る</summary>
        /// <param name="cardWidth">カード 1 枚の幅 正の有限値</param>
        /// <param name="preferredSpacing">隣のカードの中心どうしの間隔 正の有限値</param>
        /// <param name="maxWidth">並べてよい幅 カードの幅以上の有限値</param>
        /// <param name="hoverRaise">飛び出す高さ 0 以上の有限値</param>
        /// <exception cref="ArgumentOutOfRangeException">値が範囲の外 (NaN と無限大を含む) のとき</exception>
        public HandLayout(float cardWidth, float preferredSpacing, float maxWidth, float hoverRaise)
        {
            RequirePositive(cardWidth, nameof(cardWidth));
            RequirePositive(preferredSpacing, nameof(preferredSpacing));
            // NaN は比較がすべて false になるので、「以上」を満たさないことで弾く
            if (!(maxWidth >= cardWidth) || float.IsInfinity(maxWidth))
            {
                throw new ArgumentOutOfRangeException(nameof(maxWidth), maxWidth, "並べてよい幅はカードの幅以上の有限値");
            }
            if (!(hoverRaise >= 0f) || float.IsInfinity(hoverRaise))
            {
                throw new ArgumentOutOfRangeException(nameof(hoverRaise), hoverRaise, "飛び出す高さは 0 以上の有限値");
            }
            CardWidth = cardWidth;
            PreferredSpacing = preferredSpacing;
            MaxWidth = maxWidth;
            HoverRaise = hoverRaise;
        }

        /// <summary>
        /// 枚数に応じた、隣のカードの中心どうしの間隔を返す
        /// 決めた間隔で並べて並べてよい幅を超えるときは、端のカードの縁が幅の端にそろうまで詰める
        /// </summary>
        /// <param name="count">手札の枚数</param>
        /// <returns>間隔 1 枚以下なら決めた間隔 (使われない)</returns>
        public float GetSpacing(int count)
        {
            if (count <= 1) return PreferredSpacing;
            // 端から端までの幅は 間隔 × (枚数 - 1) + カードの幅 なので、それが並べてよい幅に収まる最大の間隔を求める
            float fitting = (MaxWidth - CardWidth) / (count - 1);
            return Math.Min(PreferredSpacing, fitting);
        }

        /// <summary>手札の index 枚目のカードの中心の横の位置を返す 並びの中心が 0 で、左から順に並ぶ</summary>
        /// <param name="index">左から何枚目か (0 から)</param>
        /// <param name="count">手札の枚数 1 以上</param>
        /// <returns>横の位置</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> が 0 から枚数 - 1 の範囲にないとき</exception>
        public float GetX(int index, int count)
        {
            if (index < 0 || index >= count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "添え字は 0 から枚数 - 1 まで");
            }
            // 真ん中 ((枚数 - 1) / 2 枚目) を 0 にそろえる 偶数枚のときは真ん中の 2 枚の間が 0 になる
            return (index - (count - 1) / 2f) * GetSpacing(count);
        }

        /// <summary>カードの高さ (並びの基準からの上向きの位置) を返す</summary>
        /// <param name="raised">マウスを乗せている (か選んでいる) カードなら true</param>
        /// <returns>飛び出していれば <see cref="HoverRaise"/>、そうでなければ 0</returns>
        public float GetY(bool raised) => raised ? HoverRaise : 0f;

        /// <summary>飛び出したカードの上の縁の高さを返す (並びの基準からの高さ)</summary>
        /// <param name="baseY">飛び出していないカードの中心の高さ</param>
        /// <param name="cardHeight">カード 1 枚の高さ</param>
        /// <returns>上の縁の高さ</returns>
        public float GetRaisedTop(float baseY, float cardHeight) => baseY + HoverRaise + cardHeight / 2f;

        /// <summary>
        /// ドラッグしたカードを使う線 (<see cref="IsUseDrop"/> に渡す上の縁) を返す 手札の帯の上の縁と、飛び出したカードの上の縁の高いほう
        /// 飛び出したカードの上の部分をつかんで少し動かしただけで使ってしまわないよう、カードが帯からはみ出していればカードの縁まで上げる
        /// </summary>
        /// <param name="handTop">手札の帯の上の縁の高さ</param>
        /// <param name="baseY">飛び出していないカードの中心の高さ</param>
        /// <param name="cardHeight">カード 1 枚の高さ</param>
        /// <returns>使う線の高さ</returns>
        public float GetUseLine(float handTop, float baseY, float cardHeight) => Math.Max(handTop, GetRaisedTop(baseY, cardHeight));

        /// <summary>選んだカードの上に出す「使用する」ボタンの中心の高さを返す 飛び出したカードの上の縁から隙間をあけて置く</summary>
        /// <param name="baseY">飛び出していないカードの中心の高さ</param>
        /// <param name="cardHeight">カード 1 枚の高さ</param>
        /// <param name="gap">カードの上の縁とボタンの下の縁の隙間</param>
        /// <param name="buttonHeight">ボタンの高さ</param>
        /// <returns>ボタンの中心の高さ</returns>
        public float GetUseButtonY(float baseY, float cardHeight, float gap, float buttonHeight) =>
            GetRaisedTop(baseY, cardHeight) + gap + buttonHeight / 2f;

        /// <summary>
        /// ドラッグしたカードを落とした位置で、カードを使うかを決める (Issue #26 のユーザーの判断)
        /// 手札の帯より上ならどこに落としても使い、帯の中に戻したら取り消す 縁ちょうどは帯の中として取り消す
        /// </summary>
        /// <param name="dropY">落とした位置の高さ (手札の帯と同じ座標)</param>
        /// <param name="handTop">手札の帯の上の縁の高さ</param>
        /// <returns>使うなら true NaN なら false</returns>
        public static bool IsUseDrop(float dropY, float handTop) => dropY > handTop;

        /// <summary>値が正の有限値であることを確かめる</summary>
        /// <param name="value">値</param>
        /// <param name="name">引数の名前</param>
        /// <exception cref="ArgumentOutOfRangeException">正の有限値でないとき</exception>
        private static void RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "正の有限値でなければならない");
            }
        }
    }
}
