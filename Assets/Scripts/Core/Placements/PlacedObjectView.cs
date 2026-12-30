using System;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Placements
{
    /// <summary>
    /// 見る人に見えている、盤に置かれたもの 1 つ (#134、docs/decisions/0033) 画面が Match.GetPlacedObjects で読んで表示する
    /// 置き場の値を写したもので、変えても試合の状態は変わらない 相手に見えない罠は、置いた人の問い合わせにだけ出る
    /// </summary>
    public readonly struct PlacedObjectView : IEquatable<PlacedObjectView>
    {
        /// <summary>種類</summary>
        public PlacedObjectKind Kind { get; }

        /// <summary>置いた人</summary>
        public PlayerSide Owner { get; }

        /// <summary>置かれたマス</summary>
        public BoardPosition Position { get; }

        /// <summary>
        /// 置いた人の相手から見えるか (相手から見える罠か、角灯で見えるようにされたか)
        /// 置いた人の画面が「相手には見えていない」を見せるのに使う 相手の問い合わせに出るものはいつも true
        /// </summary>
        public bool IsVisibleToOpponent { get; }

        /// <summary>作る</summary>
        /// <param name="kind">種類</param>
        /// <param name="owner">置いた人</param>
        /// <param name="position">置かれたマス</param>
        /// <param name="isVisibleToOpponent">置いた人の相手から見えるか</param>
        public PlacedObjectView(PlacedObjectKind kind, PlayerSide owner, BoardPosition position, bool isVisibleToOpponent)
        {
            Kind = kind;
            Owner = owner;
            Position = position;
            IsVisibleToOpponent = isVisibleToOpponent;
        }

        /// <summary>すべての項目が同じか</summary>
        /// <param name="other">比べる相手</param>
        /// <returns>同じなら true</returns>
        public bool Equals(PlacedObjectView other)
        {
            return Kind == other.Kind && Owner == other.Owner && Position == other.Position && IsVisibleToOpponent == other.IsVisibleToOpponent;
        }

        /// <summary>すべての項目が同じか</summary>
        /// <param name="obj">比べる相手</param>
        /// <returns>同じ <see cref="PlacedObjectView"/> なら true</returns>
        public override bool Equals(object obj)
        {
            return obj is PlacedObjectView other && Equals(other);
        }

        /// <summary>すべての項目から作るハッシュ値</summary>
        /// <returns>ハッシュ値</returns>
        public override int GetHashCode()
        {
            return HashCode.Combine(Kind, Owner, Position, IsVisibleToOpponent);
        }

        /// <summary>ログやテストの失敗表示用に "Snare Player1 (4, 5) 相手に見えない" の形にする</summary>
        /// <returns>文字列</returns>
        public override string ToString() => $"{Kind} {Owner} {Position} {(IsVisibleToOpponent ? "相手に見える" : "相手に見えない")}";
    }
}
