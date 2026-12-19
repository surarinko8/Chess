using System;

namespace Chess.Core.Board
{
    /// <summary>
    /// 盤上のマスの座標。X は右方向、Y は上方向を正とする。
    /// 盤の広さは未決定 (docs/design/game-design.md の未決定事項) のため、範囲の判定はここでは行わない。
    /// </summary>
    public readonly struct BoardPosition : IEquatable<BoardPosition>
    {
        public int X { get; }
        public int Y { get; }

        public BoardPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>指定した向きに1マス進んだ座標を返す。</summary>
        public BoardPosition Step(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return new BoardPosition(X, Y + 1);
                case Direction.Down: return new BoardPosition(X, Y - 1);
                case Direction.Left: return new BoardPosition(X - 1, Y);
                case Direction.Right: return new BoardPosition(X + 1, Y);
                default: throw new ArgumentOutOfRangeException(nameof(direction), direction, null);
            }
        }

        /// <summary>
        /// 通常移動 (上下左右1マス) で到達するのに必要な最小の手数。
        /// </summary>
        public int StepsTo(BoardPosition other)
        {
            return Math.Abs(other.X - X) + Math.Abs(other.Y - Y);
        }

        public bool Equals(BoardPosition other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is BoardPosition other && Equals(other);
        public override int GetHashCode() => unchecked((X * 397) ^ Y);
        public static bool operator ==(BoardPosition a, BoardPosition b) => a.Equals(b);
        public static bool operator !=(BoardPosition a, BoardPosition b) => !a.Equals(b);
        public override string ToString() => $"({X}, {Y})";
    }
}
