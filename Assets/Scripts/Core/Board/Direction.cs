namespace Chess.Core.Board
{
    /// <summary>
    /// 駒の通常移動の向き。通常移動は上下左右に1マスのみ (斜めはない)。
    /// </summary>
    public enum Direction
    {
        Up,
        Down,
        Left,
        Right,
    }
}
