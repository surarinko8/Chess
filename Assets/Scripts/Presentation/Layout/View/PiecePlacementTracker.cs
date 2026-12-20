using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 前回の同期のときの駒の位置を覚えておき、盤と比べて変わった駒だけを <see cref="IPiecePlacementListener"/> に伝える。
    /// docs/decisions/0013 により、駒の表示は盤が変わるたびに全部作り直さず、差分だけを直す。その差分の計算を受け持つ。
    /// UnityEngine を使わないので、Tools/Presentation.Layout.Tests で Unity を起動せずにテストできる。
    /// </summary>
    public sealed class PiecePlacementTracker
    {
        /// <summary>覚えている駒 1 つ分の状態。</summary>
        private sealed class Entry
        {
            /// <summary>前回の同期のときのマス。</summary>
            public BoardPosition Position;

            /// <summary>最後に盤で見つけた同期の番号。今の同期の番号と違えば、今回は盤にいなかった。</summary>
            public int SeenSyncNumber;
        }

        /// <summary>
        /// 盤にいる (前回の同期で見つけた) 駒。駒は参照で区別する (docs/decisions/0007)。
        /// 盤からいなくなった駒はここから外す。
        /// </summary>
        private readonly Dictionary<Piece, Entry> entries = new Dictionary<Piece, Entry>();

        /// <summary>
        /// いなくなった駒を集める入れ物。Dictionary を列挙しながら要素を外せないので、いったんここに集めてから外す。
        /// 同期のたびに新しく作らないよう使い回す。
        /// </summary>
        private readonly List<Piece> removedBuffer = new List<Piece>();

        /// <summary>今の同期の番号。同期のたびに 1 増やし、駒ごとに「どの同期で見つけたか」と比べる。</summary>
        private int syncNumber;

        /// <summary>
        /// 盤と前回の同期を比べ、変わった駒を伝える。最初の同期 (と <see cref="Reset"/> の後) では、盤のすべての駒が現れたと伝える。
        /// 現れた・動いた駒はマスを行 (Y) の小さい順、同じ行では列 (X) の小さい順に伝え、その後でいなくなった駒を伝える。
        /// </summary>
        /// <param name="board">今の盤。前回と違う盤を渡してもよい (その盤にいない駒は、いなくなったと伝える)。</param>
        /// <param name="listener">変化を受け取る側。</param>
        /// <exception cref="ArgumentNullException"><paramref name="board"/> か <paramref name="listener"/> が null のとき。</exception>
        public void Sync(GameBoard board, IPiecePlacementListener listener)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (listener == null) throw new ArgumentNullException(nameof(listener));

            syncNumber++;

            // GameBoard は駒の一覧を公開していないので、すべてのマスを調べる。
            // 同期するのは盤が変わったときだけ (毎フレームではない) で、8×8 なら 64 回の辞書の検索で済む
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    var position = new BoardPosition(x, y);
                    if (!board.TryGetPieceAt(position, out Piece piece)) continue;

                    if (entries.TryGetValue(piece, out Entry entry))
                    {
                        entry.SeenSyncNumber = syncNumber;
                        if (entry.Position == position) continue;
                        entry.Position = position;
                        listener.OnPieceMoved(piece, position);
                    }
                    else
                    {
                        entries.Add(piece, new Entry { Position = position, SeenSyncNumber = syncNumber });
                        listener.OnPieceAppeared(piece, position);
                    }
                }
            }

            removedBuffer.Clear();
            foreach (KeyValuePair<Piece, Entry> pair in entries)
            {
                if (pair.Value.SeenSyncNumber != syncNumber) removedBuffer.Add(pair.Key);
            }
            foreach (Piece piece in removedBuffer)
            {
                entries.Remove(piece);
                listener.OnPieceRemoved(piece);
            }
        }

        /// <summary>
        /// 覚えている駒をすべて忘れる。次の <see cref="Sync"/> では、盤のすべての駒が現れたと伝える。
        /// 駒の表示を作り直すとき (試合の始めなど) に、表示の側が自分のオブジェクトを片付けてから呼ぶ。
        /// </summary>
        public void Reset()
        {
            entries.Clear();
        }
    }
}
