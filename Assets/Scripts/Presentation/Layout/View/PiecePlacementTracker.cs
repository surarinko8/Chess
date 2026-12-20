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

        /// <summary>盤の駒の一覧を並べ替えるための入れ物。同期のたびに新しく作らないよう使い回す。</summary>
        private readonly List<KeyValuePair<Piece, BoardPosition>> sortedBuffer = new List<KeyValuePair<Piece, BoardPosition>>();

        /// <summary>行 (Y) の小さい順、同じ行では列 (X) の小さい順に並べる比較。デリゲートを毎回作らないよう 1 つだけ持つ。</summary>
        private static readonly Comparison<KeyValuePair<Piece, BoardPosition>> CompareByRowThenColumn = (l, r) =>
        {
            int byRow = l.Value.Y.CompareTo(r.Value.Y);
            return byRow != 0 ? byRow : l.Value.X.CompareTo(r.Value.X);
        };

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

            // 盤の駒の一覧 (駒の数だけ) を使い、全マスは調べない。
            // 一覧の順番は決まっていないので、通知の順番 (行の小さい順、同じ行では列の小さい順) を保つために並べ替える。
            // 並べ替えの費用は駒の数 n に対して O(n log n)。入れ物と比較関数は使い回す。ただし board.Pieces を foreach すると、Dictionary の構造体の列挙子がインターフェース経由で同期のたびに 1 回ボックス化される。
            // 同期は盤が変わったときだけ (毎フレームではない) なので、この小さな確保は許容する。
            sortedBuffer.Clear();
            foreach (KeyValuePair<Piece, BoardPosition> pair in board.Pieces)
            {
                sortedBuffer.Add(pair);
            }
            sortedBuffer.Sort(CompareByRowThenColumn);

            foreach (KeyValuePair<Piece, BoardPosition> pair in sortedBuffer)
            {
                Piece piece = pair.Key;
                BoardPosition position = pair.Value;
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
            sortedBuffer.Clear();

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
