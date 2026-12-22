namespace Chess.Core.Cards
{
    /// <summary>
    /// 駒から見た相対位置 (<see cref="RelativeRange"/> の 1 マス)。前方は相手のいる向き、右は駒から見て前方に向かって右。
    /// 盤の絶対の向きではないので、Player1 と Player2 で盤上のマスは逆になる。
    /// </summary>
    public readonly struct RangeOffset
    {
        /// <summary>前方へのマス数。後ろは負。</summary>
        public int Forward { get; }

        /// <summary>右へのマス数。左は負。</summary>
        public int Right { get; }

        /// <summary>相対位置を作る。</summary>
        /// <param name="forward">前方へのマス数。</param>
        /// <param name="right">右へのマス数。</param>
        public RangeOffset(int forward, int right)
        {
            Forward = forward;
            Right = right;
        }
    }
}
