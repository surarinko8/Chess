using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Moves
{
    /// <summary>
    /// 駒の種類ごとの移動の規則。1回の移動で行けるマスと、その移動のコストを求める
    /// (docs/design/game-design.md「動ける範囲と移動のコスト」「特殊能力」、#89)。
    /// docs/decisions/0021 により、駒の種類ごとのクラスがこのインターフェースを実装する。種類から規則を引くのは <see cref="MoveRules.For"/>。
    /// <para>
    /// 規則は盤の状態 (駒の位置、一度でも動いたか) を読むだけで、盤もコストも変えない。
    /// 盤の外と駒 (敵味方とも) のいるマスは行き先に含めない。コストが足りるかは見ない (試合の移動では Match が、移動開始時の処理で変わったコストを払う、docs/decisions/0025)
    /// </para>
    /// </summary>
    public interface IMoveRule
    {
        /// <summary>
        /// 駒が今の位置から1回の移動で行けるマスとコストの一覧を、呼び出し側のバッファに書く (docs/decisions/0016)。
        /// 並びは規則ごとに決まった順で、同じ盤なら毎回同じになる。
        /// </summary>
        /// <param name="board">盤。</param>
        /// <param name="piece">動かす駒。盤上にあること。</param>
        /// <param name="results">結果の書き込み先。最初に空にしてから書く。行けるマスがなければ空のまま。</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき。</exception>
        void GetMoveOptions(GameBoard board, Piece piece, List<MoveOption> results);

        /// <summary>
        /// 駒が今の位置から1回の移動で <paramref name="destination"/> へ行けるかと、そのコストを求める。
        /// 結果は <see cref="GetMoveOptions"/> の一覧と同じになる (一覧を作らずに1マスだけ調べるため。移動のたびに一覧を作らない)。
        /// </summary>
        /// <param name="board">盤。</param>
        /// <param name="piece">動かす駒。盤上にあること。</param>
        /// <param name="destination">行き先。盤の外でもよい (行けないので false)。</param>
        /// <param name="cost">行けるときはその移動のコスト。行けないときは 0。</param>
        /// <returns>行けるなら true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="board"/> か <paramref name="piece"/> が null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき。</exception>
        bool TryGetMoveCost(GameBoard board, Piece piece, BoardPosition destination, out int cost);
    }
}
