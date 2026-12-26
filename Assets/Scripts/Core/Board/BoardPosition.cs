using System;

namespace Chess.Core.Board
{
    /// <summary>
    /// 盤上のマスの座標。X は右方向、Y は上方向を正とする。
    /// 盤の広さは GameConfig で決まる (Q-01) ため、範囲の判定はここでは行わない。
    /// </summary>
    public readonly struct BoardPosition : IEquatable<BoardPosition>
    {
        /// <summary>横方向の位置。右が正。</summary>
        public int X { get; }

        /// <summary>縦方向の位置。上が正。</summary>
        public int Y { get; }

        /// <summary>座標を作る。</summary>
        /// <param name="x">横方向の位置。</param>
        /// <param name="y">縦方向の位置。</param>
        public BoardPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>指定した向きに1マス進んだ座標を返す。</summary>
        /// <param name="direction">進む向き。</param>
        /// <exception cref="ArgumentOutOfRangeException">定義されていない向きが渡されたとき。</exception>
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
        /// 上下左右に1マスずつ進んで <paramref name="other"/> に到達するのに必要な最小の手数。
        /// 縦と横の差の合計 (マンハッタン距離) になる。駒の移動のコストは駒の種類ごとの規則 (Chess.Core.Moves.IMoveRule) で決まり、これとは限らない。
        /// </summary>
        /// <param name="other">行き先の座標。</param>
        public int StepsTo(BoardPosition other)
        {
            return Math.Abs(other.X - X) + Math.Abs(other.Y - Y);
        }

        /// <summary>X と Y が両方とも等しければ同じ座標とみなす。</summary>
        public bool Equals(BoardPosition other) => X == other.X && Y == other.Y;

        /// <inheritdoc cref="Equals(BoardPosition)"/>
        public override bool Equals(object obj) => obj is BoardPosition other && Equals(other);

        /// <summary>Dictionary や HashSet のキーに使うためのハッシュ値。</summary>
        public override int GetHashCode() => unchecked((X * 397) ^ Y);

        /// <summary>2つの座標が同じマスを指すか。</summary>
        public static bool operator ==(BoardPosition a, BoardPosition b) => a.Equals(b);

        /// <summary>2つの座標が違うマスを指すか。</summary>
        public static bool operator !=(BoardPosition a, BoardPosition b) => !a.Equals(b);

        /// <summary>ログやテストの失敗表示用に "(X, Y)" の形にする。</summary>
        public override string ToString() => $"({X}, {Y})";
    }
}
