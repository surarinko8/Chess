using System;
using Chess.Core.Board;

namespace Chess.Core.Moves
{
    /// <summary>
    /// 1回の移動で行けるマスと、そこへ動くときに払うコストの組 (docs/design/game-design.md「動ける範囲と移動のコスト」、#89)。
    /// 移動の規則 (<see cref="IMoveRule"/>) が一覧として返す。画面はマスを光らせ、コストを見せるのに使う (#91)。
    /// </summary>
    public readonly struct MoveOption : IEquatable<MoveOption>
    {
        /// <summary>行けるマス。</summary>
        public BoardPosition Destination { get; }

        /// <summary>そのマスへ動くときに払うコスト 0 以上 試合 (Match.GetMoveOptions) の一覧では、移動開始時の処理で変わったあとの値 (docs/decisions/0025)</summary>
        public int Cost { get; }

        /// <summary>行けるマスとコストの組を作る。</summary>
        /// <param name="destination">行けるマス。</param>
        /// <param name="cost">そのマスへ動くときに払うコスト。</param>
        public MoveOption(BoardPosition destination, int cost)
        {
            Destination = destination;
            Cost = cost;
        }

        /// <summary>マスとコストが両方とも等しければ同じとみなす。</summary>
        /// <param name="other">比べる相手。</param>
        public bool Equals(MoveOption other) => Destination == other.Destination && Cost == other.Cost;

        /// <inheritdoc cref="Equals(MoveOption)"/>
        public override bool Equals(object obj) => obj is MoveOption other && Equals(other);

        /// <summary>Dictionary や HashSet のキーに使うためのハッシュ値。</summary>
        public override int GetHashCode() => unchecked((Destination.GetHashCode() * 397) ^ Cost);

        /// <summary>ログやテストの失敗表示用に "(X, Y) コスト N" の形にする。</summary>
        public override string ToString() => $"{Destination} コスト {Cost}";
    }
}
