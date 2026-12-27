namespace Chess.Core.Board
{
    /// <summary>
    /// 盤の上下左右の向き。プレイヤーの前方 (PlayerSideExtensions.GetForward) と、向き指定の1マスの移動 (GameBoard.TryMove など) に使う。
    /// 駒の動ける範囲は駒の種類ごとの移動の規則 (Chess.Core.Moves.IMoveRule) が決め、斜めや何マスもの移動もある (#89)。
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
