using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 駒から決まった相対位置のマスへ跳ぶ形 (峠越えの L 字、渡し舟の 2 マス先、回廊の曲がり角の 1 マスなど、#109)
    /// 間のマスは見ない (飛び越える) 止まるマスが盤の中で空いていれば行ける
    /// 相対位置の前方は持ち主から見た向きで (<see cref="RangeOffset"/>)、1P と 2P で盤の上下が逆になる
    /// </summary>
    public sealed class OffsetMoveShape : MoveShape
    {
        /// <summary>跳べる相対位置 並びが候補の並びになる 作った後に変わらない</summary>
        private readonly RangeOffset[] _offsets;

        /// <summary>間のマスを飛び越える</summary>
        public override bool Jump => true;

        /// <summary>跳べる相対位置の一覧から作る</summary>
        /// <param name="offsets">相対位置 駒のマス (0, 0) は含めない</param>
        /// <exception cref="ArgumentNullException"><paramref name="offsets"/> が null のとき</exception>
        /// <exception cref="ArgumentException">駒のマス (0, 0) が入っているとき</exception>
        public OffsetMoveShape(IEnumerable<RangeOffset> offsets)
        {
            if (offsets == null) throw new ArgumentNullException(nameof(offsets));
            _offsets = new List<RangeOffset>(offsets).ToArray();
            foreach (var offset in _offsets)
            {
                if (offset.Forward == 0 && offset.Right == 0)
                {
                    throw new ArgumentException("駒のマスへは動けない", nameof(offsets));
                }
            }
        }

        /// <summary>相対位置ごとに、盤の中で空いたマスを足す</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="results">足す先</param>
        protected override void Collect(GameBoard board, Piece piece, BoardPosition from, List<BoardPosition> results)
        {
            for (var i = 0; i < _offsets.Length; i++)
            {
                var to = _offsets[i].ToBoard(from, piece.Owner);
                if (IsFree(board, to))
                {
                    results.Add(to);
                }
            }
        }

        /// <summary>行き先がどれかの相対位置で、盤の中で空いていれば行ける</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="destination">行き先</param>
        /// <returns>行けるなら true</returns>
        protected override bool IsDestination(GameBoard board, Piece piece, BoardPosition from, BoardPosition destination)
        {
            for (var i = 0; i < _offsets.Length; i++)
            {
                if (_offsets[i].ToBoard(from, piece.Owner) == destination)
                {
                    return IsFree(board, destination);
                }
            }
            return false;
        }
    }
}
