using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 移動補助カードが出す行き先の候補の形 (仕様書「カード一覧」の移動補助、#109)
    /// docs/decisions/0024 の 3-A により、カードは行けるマスの一覧を出し、使う人はその中から行き先を選ぶ
    /// 形は盤の状態 (駒の位置) を読むだけで、盤を変えない 盤の外と駒のいるマスは候補に含めない (敵の駒がいるマスには入れない、#11)
    /// 移動のタイミング (移動開始時の断り) は形では見ず、部品 (<see cref="MoveEffect"/>) が場面を通して見る
    /// 形は作った後に変わらないので、カードの定義 (CardCatalog) で 1 度だけ作って使い回す
    /// </summary>
    public abstract class MoveShape
    {
        /// <summary>
        /// 間のマスを飛び越える移動か (ナイトの L 字、渡し舟、どこへでも) 飛び越える移動は、移動中のタイミングを止まるマスだけで呼ぶ (docs/decisions/0025 の 3-A)
        /// false なら、まっすぐに 1 マスずつ進み、入ったマスごとに移動中を呼ぶ
        /// </summary>
        public abstract bool Jump { get; }

        /// <summary>
        /// 駒が今の位置からこの形で行けるマスを、呼び出し側のバッファに書く (docs/decisions/0016 と同じ形)
        /// 並びは形ごとに決まった順で、同じ盤なら毎回同じになる 駒が盤上にないときは空にする
        /// </summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        public void GetDestinations(GameBoard board, Piece piece, List<BoardPosition> results)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (piece == null) throw new ArgumentNullException(nameof(piece));
            if (results == null) throw new ArgumentNullException(nameof(results));
            results.Clear();
            if (!board.TryGetPosition(piece, out var from))
            {
                return;
            }
            Collect(board, piece, from, results);
        }

        /// <summary>
        /// 駒が今の位置からこの形で <paramref name="destination"/> へ行けるかを返す 結果は <see cref="GetDestinations"/> の一覧に入っているかと同じ
        /// 使うときの確かめで一覧を作らずに済むよう、1 マスだけ調べる
        /// </summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="destination">行き先 盤の外でもよい (行けないので false)</param>
        /// <returns>行けるなら true 駒が盤上にないときは false</returns>
        /// <exception cref="ArgumentNullException"><paramref name="board"/> か <paramref name="piece"/> が null のとき</exception>
        public bool Contains(GameBoard board, Piece piece, BoardPosition destination)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (piece == null) throw new ArgumentNullException(nameof(piece));
            if (!board.TryGetPosition(piece, out var from))
            {
                return false;
            }
            return IsDestination(board, piece, from, destination);
        }

        /// <summary>行けるマスを <paramref name="results"/> に足す 盤の外と駒のいるマスは足さない</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="results">足す先 空で渡される</param>
        protected abstract void Collect(GameBoard board, Piece piece, BoardPosition from, List<BoardPosition> results);

        /// <summary>行き先がこの形で行けるマスかを返す <see cref="Collect"/> の一覧と同じ結果にする</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="destination">行き先</param>
        /// <returns>行けるなら true</returns>
        protected abstract bool IsDestination(GameBoard board, Piece piece, BoardPosition from, BoardPosition destination);

        /// <summary>マスが盤の中で、駒がいないか (止まれるか、通り抜けられるか)</summary>
        /// <param name="board">盤</param>
        /// <param name="position">調べるマス</param>
        /// <returns>盤の中の空いたマスなら true</returns>
        protected static bool IsFree(GameBoard board, BoardPosition position)
        {
            return board.Contains(position) && !board.TryGetPieceAt(position, out _);
        }
    }
}
