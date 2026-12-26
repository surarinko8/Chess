using System;
using Chess.Core.Pieces;

namespace Chess.Core.Moves
{
    /// <summary>
    /// 駒の種類から移動の規則 (<see cref="IMoveRule"/>) を引く (docs/design/game-design.md「動ける範囲と移動のコスト」、#89、docs/decisions/0021)。
    /// 規則は状態を持たないので、種類ごとに1つだけ作って使い回す (移動のたびに作らない)。
    /// </summary>
    public static class MoveRules
    {
        /// <summary>ポーンの規則。</summary>
        private static readonly IMoveRule Pawn = new PawnMoveRule();

        /// <summary>ナイトの規則。</summary>
        private static readonly IMoveRule Knight = new KnightMoveRule();

        /// <summary>ビショップの規則。</summary>
        private static readonly IMoveRule Bishop = new BishopMoveRule();

        /// <summary>ルークの規則。</summary>
        private static readonly IMoveRule Rook = new RookMoveRule();

        /// <summary>クイーンの規則。</summary>
        private static readonly IMoveRule Queen = new QueenMoveRule();

        /// <summary>キングの規則。</summary>
        private static readonly IMoveRule King = new KingMoveRule();

        /// <summary>駒の種類の移動の規則を返す。同じ種類には同じインスタンスを返す。</summary>
        /// <param name="kind">駒の種類。</param>
        /// <returns>その種類の規則。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> が定義されていない値のとき。</exception>
        public static IMoveRule For(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.Pawn: return Pawn;
                case PieceKind.Knight: return Knight;
                case PieceKind.Bishop: return Bishop;
                case PieceKind.Rook: return Rook;
                case PieceKind.Queen: return Queen;
                case PieceKind.King: return King;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない駒の種類。");
            }
        }
    }
}
