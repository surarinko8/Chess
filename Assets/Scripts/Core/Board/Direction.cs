namespace Chess.Core.Board
{
    /// <summary>
    /// 駒の通常移動の向き。通常移動は上下左右に1マスのみ (斜めはない)。
    /// </summary>
    public enum Direction
    {
        /// <summary>上 (Y が増える向き)。</summary>
        Up,

        /// <summary>下 (Y が減る向き)。</summary>
        Down,

        /// <summary>左 (X が減る向き)。</summary>
        Left,

        /// <summary>右 (X が増える向き)。</summary>
        Right,
    }
}
