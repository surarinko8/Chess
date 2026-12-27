using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Moves
{
    /// <summary>
    /// ナイトの移動の規則 (docs/design/game-design.md「動ける範囲と移動のコスト」、#89、docs/decisions/0021)。
    /// L 字 (縦か横に2マス進んで、直角に1マス) の8マス。間の駒は飛び越える。1回につき2。
    /// コストの持ち越し (特殊能力) は移動の規則ではなく、手番のコストで扱う (#90)。
    /// 行き先の並びは <see cref="Offsets"/> の順。
    /// </summary>
    public sealed class KnightMoveRule : IMoveRule
    {
        /// <summary>1回の移動のコスト。仕様で決まっている (「1回につき2」)。</summary>
        public const int CostPerMove = 2;

        /// <summary>今の位置から跳べる8マスへのずれ。上寄りから順に並べる。</summary>
        private static readonly (int X, int Y)[] Offsets =
        {
            (1, 2), (-1, 2), (2, 1), (-2, 1), (2, -1), (-2, -1), (1, -2), (-1, -2),
        };

        /// <summary>L 字の8マスのうち、盤の中で駒のいないマスを一覧に書く。間のマスは見ない (飛び越える)。</summary>
        /// <param name="board">盤。</param>
        /// <param name="piece">動かす駒。盤上にあること。</param>
        /// <param name="results">結果の書き込み先。最初に空にしてから書く。</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき。</exception>
        public void GetMoveOptions(GameBoard board, Piece piece, List<MoveOption> results)
        {
            var from = MoveRuleArguments.RequirePosition(board, piece);
            if (results == null) throw new ArgumentNullException(nameof(results));
            results.Clear();

            for (int i = 0; i < Offsets.Length; i++)
            {
                var to = new BoardPosition(from.X + Offsets[i].X, from.Y + Offsets[i].Y);
                if (MoveRuleArguments.IsFree(board, to))
                {
                    results.Add(new MoveOption(to, CostPerMove));
                }
            }
        }

        /// <summary>行き先が L 字の8マスのどれかで、盤の中で駒がいなければ行ける。</summary>
        /// <param name="board">盤。</param>
        /// <param name="piece">動かす駒。盤上にあること。</param>
        /// <param name="destination">行き先。</param>
        /// <param name="cost">行けるときは <see cref="CostPerMove"/>。行けないときは 0。</param>
        /// <returns>行けるなら true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="board"/> か <paramref name="piece"/> が null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき。</exception>
        public bool TryGetMoveCost(GameBoard board, Piece piece, BoardPosition destination, out int cost)
        {
            var from = MoveRuleArguments.RequirePosition(board, piece);
            cost = 0;
            var offset = (X: destination.X - from.X, Y: destination.Y - from.Y);
            for (int i = 0; i < Offsets.Length; i++)
            {
                if (Offsets[i] == offset)
                {
                    if (!MoveRuleArguments.IsFree(board, destination))
                    {
                        return false;
                    }
                    cost = CostPerMove;
                    return true;
                }
            }
            return false;
        }
    }
}
