using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 相手の駒から離れる向きへ、縦・横・斜めのどれか 1 方向にまっすぐ最大のマス数まで進む形 (霧の退き、仕様書「カード一覧」、#135)
    /// 離れる向きは、相手の駒から自分の駒への向きとの角度が 90 度より小さい向き (内積が正、ユーザーの判断、docs/decisions/0037)
    /// 例: 相手が真下にいれば上・左上・右上の 3 方向 途中に駒があればその手前で止まり、入ったマスごとに移動中のタイミングを呼ぶ
    /// 向きは盤の上の向きで決まり、持ち主によって変わらない 相手の駒が盤にないときは候補がない
    /// </summary>
    public sealed class AwayLineMoveShape : MoveShape
    {
        /// <summary>縦・横・斜めの 8 方向 (盤の上の 1 マス分のずれ) 並びが候補の並びになり、同じ向きの中は近い順</summary>
        private static readonly (int X, int Y)[] Directions =
        {
            (0, 1), (1, 1), (1, 0), (1, -1), (0, -1), (-1, -1), (-1, 0), (-1, 1),
        };

        /// <summary>進める最大のマス数 1 以上</summary>
        public int MaxDistance { get; }

        /// <summary>間のマスを 1 マスずつ進む</summary>
        public override bool Jump => false;

        /// <summary>最大のマス数を決めて作る</summary>
        /// <param name="maxDistance">進める最大のマス数 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistance"/> が 1 未満のとき</exception>
        public AwayLineMoveShape(int maxDistance)
        {
            if (maxDistance < 1) throw new ArgumentOutOfRangeException(nameof(maxDistance), maxDistance, "マス数は 1 以上");
            MaxDistance = maxDistance;
        }

        /// <summary>離れる向きごとに、盤の端か駒の手前まで (最大のマス数まで) のマスを近い順に足す</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="results">足す先</param>
        protected override void Collect(GameBoard board, Piece piece, BoardPosition from, List<BoardPosition> results)
        {
            if (!TryFindOpponent(board, piece, out var opponent))
            {
                return;
            }
            for (var i = 0; i < Directions.Length; i++)
            {
                if (!IsAway(from, opponent, Directions[i]))
                {
                    continue;
                }
                for (var distance = 1; distance <= MaxDistance; distance++)
                {
                    var to = new BoardPosition(from.X + Directions[i].X * distance, from.Y + Directions[i].Y * distance);
                    // 盤の外か駒のいるマスに当たったら、その向きは終わり (通り抜けられない)
                    if (!IsFree(board, to))
                    {
                        break;
                    }
                    results.Add(to);
                }
            }
        }

        /// <summary>行き先が離れる向きの線の上で最大のマス数以内にあり、途中と行き先に駒がいなければ行ける</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="from">駒の今のマス</param>
        /// <param name="destination">行き先</param>
        /// <returns>行けるなら true</returns>
        protected override bool IsDestination(GameBoard board, Piece piece, BoardPosition from, BoardPosition destination)
        {
            if (!TryFindOpponent(board, piece, out var opponent))
            {
                return false;
            }
            for (var i = 0; i < Directions.Length; i++)
            {
                if (!IsAway(from, opponent, Directions[i]))
                {
                    continue;
                }
                for (var distance = 1; distance <= MaxDistance; distance++)
                {
                    var to = new BoardPosition(from.X + Directions[i].X * distance, from.Y + Directions[i].Y * distance);
                    if (!IsFree(board, to))
                    {
                        break;
                    }
                    if (to == destination)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>向きが、相手の駒から自分の駒への向きとの角度が 90 度より小さい (内積が正) か</summary>
        /// <param name="from">自分の駒のマス</param>
        /// <param name="opponent">相手の駒のマス</param>
        /// <param name="direction">調べる向き</param>
        /// <returns>離れる向きなら true</returns>
        private static bool IsAway(BoardPosition from, BoardPosition opponent, (int X, int Y) direction)
        {
            // 直角 (内積 0) は離れも近づきもしない向きとして入れない (ユーザーの判断、docs/decisions/0037)
            var dx = from.X - opponent.X;
            var dy = from.Y - opponent.Y;
            return dx * direction.X + dy * direction.Y > 0;
        }

        /// <summary>動かす駒とは持ち主の違う駒のマスを探す</summary>
        /// <param name="board">盤</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="position">相手の駒のマス 見つからなければ既定値</param>
        /// <returns>見つかれば true</returns>
        private static bool TryFindOpponent(GameBoard board, Piece piece, out BoardPosition position)
        {
            // 盤の一覧 (GameBoard.Pieces) を回すと列挙子を作るので、画面が候補を問い合わせるたびに生成しないよう、マスを順に引く
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var square = new BoardPosition(x, y);
                    if (board.TryGetPieceAt(square, out var other) && other.Owner != piece.Owner)
                    {
                        position = square;
                        return true;
                    }
                }
            }
            position = default;
            return false;
        }
    }
}
