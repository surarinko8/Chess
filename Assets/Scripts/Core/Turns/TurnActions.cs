using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Turns
{
    /// <summary>
    /// コストを払う行動。盤とコストを組み合わせる。
    /// docs/decisions/0008 により、GameBoard はコストを知らないまま、この静的クラスが連携する。
    /// </summary>
    public static class TurnActions
    {
        /// <summary>移動1回のコスト。仕様で決まっている (「移動は1コスト」)。</summary>
        public const int MoveCost = 1;

        /// <summary>
        /// 駒を1マス動かし、成功したときだけ移動のコストを払う。
        /// 動けない (盤の外・駒がいるマス) ときと、コストが足りないときは、盤もコストも変えずに false を返す。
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

            // 先に両方の条件を確かめる。動かしてから払えないと分かると、盤を元に戻す処理が要るため。
            if (!cost.CanPay(MoveCost) || !board.CanMove(piece, direction))
            {
                return false;
            }
            board.TryMove(piece, direction);
            cost.TryPay(MoveCost);
            return true;
        }
    

        /// <summary>
        /// 駒が今動けるマスの一覧を返す。コストが MoveCost に足りなければ空、足りれば盤の一覧 (GameBoard.GetMovablePositions) を返す。
        /// コストの判断はここ、盤の形の判断は盤、と分ける (docs/decisions/0008)。#25 の移動先の強調表示はこちらを使う想定。
        /// </summary>
        /// <param name="board">盤。</param>
        /// <param name="cost">コストの残り。</param>
        /// <param name="piece">調べる駒。</param>
        /// <returns>動けるマスの読み取り専用の一覧。並びは盤の一覧と同じ。</returns>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき。</exception>
        public static IReadOnlyList<BoardPosition> GetMovablePositions(GameBoard board, TurnCost cost, Piece piece)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (cost == null) throw new ArgumentNullException(nameof(cost));
            if (piece == null) throw new ArgumentNullException(nameof(piece));

            // コスト不足でも盤上にない駒は呼び出し側の誤りなので、先に盤へ問い合わせて例外を一貫させる。
            var positions = board.GetMovablePositions(piece);
            return cost.CanPay(MoveCost) ? positions : Array.AsReadOnly(Array.Empty<BoardPosition>());
        }
    }
}
