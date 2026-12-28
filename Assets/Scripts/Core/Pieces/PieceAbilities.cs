using System;

namespace Chess.Core.Pieces
{
    /// <summary>
    /// 駒の特殊能力のうち、Core の他の部品が値として引くもの (docs/design/game-design.md「特殊能力」)。
    /// 駒ごとに違うのは数値だけなので、移動の規則 (MoveRules) やデッキタイプの対応 (DeckTypeExtensions) と同じく、駒の種類から値を引く形にした。
    /// docs/decisions/0022 により、能力をクラスにせず値で引く。他の駒の特殊能力 (Q-10〜Q-13) は未決定なので、ここには足していない。
    /// </summary>
    public static class PieceAbilities
    {
        /// <summary>ナイトが次の自分の手番に持ち越せるコストの上限 (仕様で決まった値)。</summary>
        public const int KnightCostCarryLimit = 1;

        /// <summary>手番で使わなかったコストを、次の自分の手番に持ち越せる量の上限を返す。</summary>
        /// <param name="kind">駒の種類。</param>
        /// <returns>ナイトは <see cref="KnightCostCarryLimit"/>、ほかの駒は 0 (持ち越さない)。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> が定義されていない値のとき。</exception>
        public static int CostCarryLimit(this PieceKind kind)
        {
            // 列挙の並びに頼らず 1 つずつ対応させ、駒を足したときに持ち越しの有無を決め忘れないようにする。
            switch (kind)
            {
                case PieceKind.Knight: return KnightCostCarryLimit;
                case PieceKind.Pawn:
                case PieceKind.Bishop:
                case PieceKind.Rook:
                case PieceKind.Queen:
                case PieceKind.King:
                    return 0;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない駒の種類。");
            }
        }
    }
}
