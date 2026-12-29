using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Moves
{
    /// <summary>
    /// 決まった向きにまっすぐ進む駒 (ポーン・ビショップ・ルーク・クイーン・キング) の移動の規則の共通部分
    /// (docs/design/game-design.md「動ける範囲と移動のコスト」、#89)。docs/decisions/0021 により、駒の種類ごとのクラスがこれを継承し、向きと最大の距離だけを決める。
    /// <para>
    /// 途中のマスに駒がいると、その先へは進めない (通り抜けられない)。駒のいるマスと盤の外は行き先に含めない。
    /// コストは <see cref="GetCost"/> で決める (既定は進んだマスの数 × <see cref="CostPerSquare"/>)。
    /// </para>
    /// </summary>
    public abstract class LineMoveRule : IMoveRule
    {
        /// <summary>1マス進むごとのコスト。仕様で決まっている (「1マスにつき1」)。</summary>
        public const int CostPerSquare = 1;

        /// <summary>距離の上限がない (盤の端か駒の手前まで進める) ことを表す最大の距離。</summary>
        protected const int Unlimited = int.MaxValue;

        /// <summary>
        /// 駒が進める向きの一覧を返す。各要素は縦・横・斜めの1マス分のずれ (X と Y はそれぞれ -1・0・1 で、両方 0 ではない)。
        /// 一覧の並びが行き先の一覧の並びになる。呼ぶたびに配列を作らないよう、実装は static readonly の配列を返す。
        /// </summary>
        /// <param name="owner">駒の持ち主。前方 (相手のいる向き) が持ち主で変わる駒のために渡す。</param>
        /// <returns>向きの一覧。呼び出し側は書き換えない。</returns>
        protected abstract (int X, int Y)[] GetDirections(PlayerSide owner);

        /// <summary>その向きに進める最大のマス数を返す。上限がなければ <see cref="Unlimited"/>。</summary>
        /// <param name="board">盤。一度でも動いたかを読む駒のために渡す。</param>
        /// <param name="piece">動かす駒。</param>
        /// <param name="directionIndex"><see cref="GetDirections"/> の一覧の中の、向きの位置。</param>
        /// <returns>1 以上のマス数。</returns>
        protected abstract int GetMaxDistance(GameBoard board, Piece piece, int directionIndex);

        /// <summary>
        /// その向きに distance マス進んだときのコストを返す。既定は進んだマスの数 × <see cref="CostPerSquare"/>。
        /// 「1マスにつき1」の例外がある駒 (ポーンの最初の2マス) だけが上書きする。
        /// </summary>
        /// <param name="board">盤。</param>
        /// <param name="piece">動かす駒。</param>
        /// <param name="directionIndex"><see cref="GetDirections"/> の一覧の中の、向きの位置。</param>
        /// <param name="distance">進んだマス数 (1 以上)。</param>
        /// <returns>コスト。</returns>
        protected virtual int GetCost(GameBoard board, Piece piece, int directionIndex, int distance)
        {
            return distance * CostPerSquare;
        }

        /// <summary>
        /// 向きごとに、盤の端か駒の手前まで (最大の距離まで) のマスを、近い順に一覧に書く。
        /// 並びは <see cref="GetDirections"/> の向きの順で、同じ向きの中は近い順。
        /// </summary>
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

            var directions = GetDirections(piece.Owner);
            for (int i = 0; i < directions.Length; i++)
            {
                int maxDistance = GetMaxDistance(board, piece, i);
                var position = from;
                // 1マスずつ進み、盤の外か駒のいるマスに当たったらその向きは終わり (通り抜けられない)
                for (int distance = 1; distance <= maxDistance; distance++)
                {
                    position = new BoardPosition(position.X + directions[i].X, position.Y + directions[i].Y);
                    if (!MoveRuleArguments.IsFree(board, position))
                    {
                        break;
                    }
                    results.Add(new MoveOption(position, GetCost(board, piece, i, distance)));
                }
            }
        }

        /// <summary>
        /// 行き先が、進める向きのどれかの線の上にあり、最大の距離以内で、途中と行き先に駒がいなければ行ける。
        /// </summary>
        /// <param name="board">盤。</param>
        /// <param name="piece">動かす駒。盤上にあること。</param>
        /// <param name="destination">行き先。</param>
        /// <param name="cost">行けるときは <see cref="GetCost"/> のコスト。行けないときは 0。</param>
        /// <returns>行けるなら true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="board"/> か <paramref name="piece"/> が null のとき。</exception>
        /// <exception cref="ArgumentException">その駒が盤上にないとき。</exception>
        public bool TryGetMoveCost(GameBoard board, Piece piece, BoardPosition destination, out int cost)
        {
            var from = MoveRuleArguments.RequirePosition(board, piece);
            cost = 0;

            int dx = destination.X - from.X;
            int dy = destination.Y - from.Y;
            int distance = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (distance == 0)
            {
                return false;
            }
            // 縦・横・斜めのまっすぐな線の上にないマス (例: 横に2・縦に1) には、どの向きに進んでも届かない
            if ((dx != 0 && Math.Abs(dx) != distance) || (dy != 0 && Math.Abs(dy) != distance))
            {
                return false;
            }

            var step = (X: Math.Sign(dx), Y: Math.Sign(dy));
            var directions = GetDirections(piece.Owner);
            for (int i = 0; i < directions.Length; i++)
            {
                if (directions[i] != step)
                {
                    continue;
                }
                if (distance > GetMaxDistance(board, piece, i))
                {
                    return false;
                }
                // 一覧と同じく、行き先までの途中のマスと行き先が盤の中で空いていること
                var position = from;
                for (int d = 1; d <= distance; d++)
                {
                    position = new BoardPosition(position.X + step.X, position.Y + step.Y);
                    if (!MoveRuleArguments.IsFree(board, position))
                    {
                        return false;
                    }
                }
                cost = GetCost(board, piece, i, distance);
                return true;
            }
            return false;
        }
    }
}
