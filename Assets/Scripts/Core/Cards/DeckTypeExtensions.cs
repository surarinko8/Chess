using System;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 駒の種類とデッキタイプの対応 (docs/design/game-design.md「駒とデッキタイプ」、docs/decisions/0018)。
    /// 駒ごとに違うのはデッキタイプだけなので、駒の種類からそのままデッキタイプが決まる。
    /// </summary>
    public static class DeckTypeExtensions
    {
        /// <summary>駒の種類から、その駒のデッキタイプを返す。</summary>
        /// <param name="kind">駒の種類。</param>
        /// <returns>その駒のデッキタイプ (<see cref="DeckType.Common"/> は返さない)。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> が定義されていない値のとき。</exception>
        public static DeckType ToDeckType(this PieceKind kind)
        {
            // 列挙の並びに頼って数値で変換すると、どちらかに値を足したときに黙ってずれるので、1 つずつ対応させる。
            switch (kind)
            {
                case PieceKind.Pawn: return DeckType.Pawn;
                case PieceKind.Knight: return DeckType.Knight;
                case PieceKind.Bishop: return DeckType.Bishop;
                case PieceKind.Rook: return DeckType.Rook;
                case PieceKind.Queen: return DeckType.Queen;
                case PieceKind.King: return DeckType.King;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない駒の種類。");
            }
        }

        /// <summary>このデッキタイプのカードを、その駒のデッキで使えるかを返す。</summary>
        /// <param name="deckType">カードのデッキタイプ。</param>
        /// <param name="kind">デッキの持ち主の駒の種類。</param>
        /// <returns>共通か、駒のデッキタイプと同じなら true。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> が定義されていない値のとき。</exception>
        public static bool IsUsableBy(this DeckType deckType, PieceKind kind)
        {
            return deckType == DeckType.Common || deckType == kind.ToDeckType();
        }
    }
}
