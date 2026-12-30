using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 左右の隣にいる相手の駒の、持ち主から見て 1 マス前 (自分から見て斜め前) へ行く形 (通りがけの一突き、仕様書「カード一覧」、#135)
    /// 左右の隣に相手の駒がいなければ候補はない 「直前の相手の手番に移動してきたか」は形では見ず、条件の部品 (<see cref="OpponentMovedBesideEffect"/>) が見る
    /// 1 マスの斜めの移動なので、移動中のタイミングは行き先の 1 マスだけで呼ぶ
    /// </summary>
    public sealed class EnPassantMoveShape : MoveShape
    {
        /// <summary>左右の隣へのずれ (右・左) 並びが候補の並びになる</summary>
        private static readonly RangeOffset[] Sides = { new RangeOffset(0, 1), new RangeOffset(0, -1) };

        /// <summary>1 マスの移動なので、飛び越えるかどうかで違いはない 行き先だけで移動中を呼ぶ</summary>
        public override bool Jump => true;

        /// <summary>右の隣、左の隣の順に、相手の駒がいればその 1 マス前を、空いていれば足す</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="results">足す先</param>
        protected override void Collect(GameBoard board, Piece piece, BoardPosition from, List<BoardPosition> results)
        {
            for (var i = 0; i < Sides.Length; i++)
            {
                if (TryGetDestination(board, piece, from, Sides[i], out var destination))
                {
                    results.Add(destination);
                }
            }
        }

        /// <summary>行き先が、左右の隣の相手の駒の 1 マス前で、空いていれば行ける</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="destination">行き先</param>
        /// <returns>行けるなら true</returns>
        protected override bool IsDestination(GameBoard board, Piece piece, BoardPosition from, BoardPosition destination)
        {
            for (var i = 0; i < Sides.Length; i++)
            {
                if (TryGetDestination(board, piece, from, Sides[i], out var candidate) && candidate == destination)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>片側の隣に相手の駒がいれば、その 1 マス前のマスを返す</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="side">隣へのずれ</param>
        /// <param name="destination">行き先 なければ既定値</param>
        /// <returns>隣に相手の駒がいて、その 1 マス前が盤の中で空いていれば true</returns>
        private static bool TryGetDestination(GameBoard board, Piece piece, BoardPosition from, RangeOffset side, out BoardPosition destination)
        {
            destination = default;
            var beside = side.ToBoard(from, piece.Owner);
            if (!board.TryGetPieceAt(beside, out var other) || other.Owner == piece.Owner)
            {
                return false;
            }
            // 前方は動かす駒の持ち主から見た向き (相手の駒の向きではない、仕様書の「自分から見て斜め前」)
            var front = new RangeOffset(1, side.Right).ToBoard(from, piece.Owner);
            if (!IsFree(board, front))
            {
                return false;
            }
            destination = front;
            return true;
        }
    }
}
