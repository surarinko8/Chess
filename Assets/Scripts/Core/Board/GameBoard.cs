using System;
using System.Collections.Generic;
using Chess.Core.Config;

namespace Chess.Core.Board
{
    /// <summary>
    /// 盤の範囲と、盤上の駒の位置を管理する。広さは GameConfig から取る (Q-01 が未決定のため)。
    /// 駒は呼び出し側が決めた整数の ID で区別し、体力など駒の他の情報はここでは持たない。
    /// 移動のコスト (#18)、敵駒のいるマスへの扱いと初期配置 (#11) はここでは扱わない。
    /// </summary>
    public sealed class GameBoard
    {
        /// <summary>駒の ID から現在位置への対応。</summary>
        private readonly Dictionary<int, BoardPosition> _positions = new Dictionary<int, BoardPosition>();

        /// <summary>駒のいるマスから駒の ID への対応。マスが埋まっているかを素早く調べるために持つ。</summary>
        private readonly Dictionary<BoardPosition, int> _occupants = new Dictionary<BoardPosition, int>();

        /// <summary>盤の幅 (マス数)。</summary>
        public int Width { get; }

        /// <summary>盤の高さ (マス数)。</summary>
        public int Height { get; }

        /// <summary>設定の幅・高さで空の盤を作る。</summary>
        /// <param name="config">盤の広さを持つ設定。</param>
        /// <exception cref="ArgumentNullException"><paramref name="config"/> が null のとき。</exception>
        public GameBoard(GameConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            Width = config.BoardWidth;
            Height = config.BoardHeight;
        }

        /// <summary>座標が盤の範囲内か。左下 (0, 0) から (Width-1, Height-1) まで。</summary>
        /// <param name="position">調べる座標。</param>
        public bool Contains(BoardPosition position)
        {
            return position.X >= 0 && position.X < Width && position.Y >= 0 && position.Y < Height;
        }

        /// <summary>駒を盤上に置く。</summary>
        /// <param name="pieceId">駒の ID。</param>
        /// <param name="position">置くマス。</param>
        /// <exception cref="ArgumentOutOfRangeException">盤の外のとき。</exception>
        /// <exception cref="ArgumentException">その駒が既に盤上にある、またはそのマスに別の駒がいるとき。</exception>
        public void Place(int pieceId, BoardPosition position)
        {
            if (!Contains(position))
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, "盤の外には置けない。");
            }
            if (_positions.ContainsKey(pieceId))
            {
                throw new ArgumentException("その駒は既に盤上にある。", nameof(pieceId));
            }
            if (_occupants.ContainsKey(position))
            {
                throw new ArgumentException("そのマスには別の駒がいる。", nameof(position));
            }
            _positions[pieceId] = position;
            _occupants[position] = pieceId;
        }

        /// <summary>駒の現在位置を取得する。</summary>
        /// <param name="pieceId">駒の ID。</param>
        /// <param name="position">見つかった位置。盤上にないときは既定値。</param>
        /// <returns>駒が盤上にあれば true。</returns>
        public bool TryGetPosition(int pieceId, out BoardPosition position)
        {
            return _positions.TryGetValue(pieceId, out position);
        }

        /// <summary>
        /// 駒を指定の向きに1マス動かす。
        /// 盤の外や駒のいるマスへの移動はゲーム中に普通に試されるので、例外ではなく戻り値で失敗を返す。
        /// 呼び出し側 (コストの支払い、Unity の操作) は、成功したときだけ先へ進めばよい。失敗時は駒の位置を変えない。
        /// 駒のいるマスへの移動は敵駒の扱いが未決定 (#11) のため、仮に失敗として扱う。
        /// </summary>
        /// <param name="pieceId">動かす駒の ID。</param>
        /// <param name="direction">進む向き。</param>
        /// <returns>動かせたら true。</returns>
        /// <exception cref="ArgumentException">その駒が盤上にないとき (呼び出し側の誤り)。</exception>
        public bool TryMove(int pieceId, Direction direction)
        {
            if (!_positions.TryGetValue(pieceId, out var from))
            {
                throw new ArgumentException("その駒は盤上にない。", nameof(pieceId));
            }
            var to = from.Step(direction);
            if (!Contains(to) || _occupants.ContainsKey(to))
            {
                return false;
            }
            _occupants.Remove(from);
            _occupants[to] = pieceId;
            _positions[pieceId] = to;
            return true;
        }
    }
}
