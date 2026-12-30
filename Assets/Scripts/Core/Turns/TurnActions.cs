using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Moves;
using Chess.Core.Pieces;

namespace Chess.Core.Turns
{
    /// <summary>
    /// コストを払う行動。盤とコストを組み合わせる。
    /// docs/decisions/0008 により、GameBoard はコストを知らないまま、この静的クラスが連携する。
    /// 移動の行き先とコストは、駒の種類ごとの移動の規則 (<see cref="MoveRules"/>) で決める (#89、docs/decisions/0021)。
    /// </summary>
    public static class TurnActions
    {
        /// <summary>
        /// 駒を行き先へ動かし、その移動のコスト (駒の種類ごとの規則で決まる) を払う。
        /// 行き先がその駒の動ける範囲にない (盤の外・駒のいるマス・途中を駒に遮られたマスを含む) ときと、コストが足りないときは、盤もコストも変えずに false を返す。
        /// </summary>
        /// <param name="board">盤。</param>
        /// <param name="cost">コストの残り。</param>
        /// <param name="piece">動かす駒。</param>
        /// <param name="destination">行き先のマス。</param>
        /// <returns>動かして払えたら true。</returns>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき。</exception>
        public static bool TryMoveTo(GameBoard board, TurnCost cost, Piece piece, BoardPosition destination)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (cost == null) throw new ArgumentNullException(nameof(cost));
            if (piece == null) throw new ArgumentNullException(nameof(piece));

            // 先に両方の条件を確かめる。動かしてから払えないと分かると、盤を元に戻す処理が要るため。
            if (!MoveRules.For(piece.Kind).TryGetMoveCost(board, piece, destination, out var moveCost) || !cost.CanPayMove(moveCost))
            {
                return false;
            }
            board.TryMoveTo(piece, destination);
            // 通常の移動は、移動にだけ使える残り (追い風、docs/decisions/0037) から先に払う
            cost.TryPayMove(moveCost, out _);
            return true;
        }

        /// <summary>
        /// 駒を指定の向きに1マス動かし、その移動のコストを払う。1マス先への <see cref="TryMoveTo"/> と同じで、
        /// その駒の規則で1マス先へ行けなければ (ナイトやビショップの上下左右など) 動かない (#89)。
        /// 画面が行き先指定の移動に替わるまでの、向き指定の操作のために残している。
        /// </summary>
        /// <param name="board">盤。</param>
        /// <param name="cost">コストの残り。</param>
        /// <param name="piece">動かす駒。</param>
        /// <param name="direction">進む向き。</param>
        /// <returns>動かして払えたら true。</returns>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき。</exception>
        public static bool TryMove(GameBoard board, TurnCost cost, Piece piece, Direction direction)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (cost == null) throw new ArgumentNullException(nameof(cost));
            if (piece == null) throw new ArgumentNullException(nameof(piece));
            if (!board.TryGetPosition(piece, out var from))
            {
                throw new ArgumentException("その駒は盤上にない。", nameof(piece));
            }
            return TryMoveTo(board, cost, piece, from.Step(direction));
        }

        /// <summary>
        /// 駒が今行けるマスのうち、コストの残りで払えるものの一覧を、呼び出し側のバッファに書く (docs/decisions/0016)。
        /// 並びは駒の種類の規則の一覧 (<see cref="IMoveRule.GetMoveOptions"/>) と同じで、払えないものを飛ばす。
        /// コストの判断はここ、行き先の判断は規則、と分ける (docs/decisions/0008、0021)。
        /// </summary>
        /// <param name="board">盤。</param>
        /// <param name="cost">コストの残り。</param>
        /// <param name="piece">調べる駒。</param>
        /// <param name="results">結果の書き込み先。最初に空にしてから書く。</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき。</exception>
        public static void GetAffordableMoveOptions(GameBoard board, TurnCost cost, Piece piece, List<MoveOption> results)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (cost == null) throw new ArgumentNullException(nameof(cost));
            if (piece == null) throw new ArgumentNullException(nameof(piece));
            if (results == null) throw new ArgumentNullException(nameof(results));

            MoveRules.For(piece.Kind).GetMoveOptions(board, piece, results);
            // 払えないものを前から詰めて取り除く。RemoveAll は条件の委譲を作るので、クリックのたびに呼ばれても生成しないよう手で詰める
            int kept = 0;
            for (int i = 0; i < results.Count; i++)
            {
                if (cost.CanPayMove(results[i].Cost))
                {
                    results[kept++] = results[i];
                }
            }
            results.RemoveRange(kept, results.Count - kept);
        }
    }
}
