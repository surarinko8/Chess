using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 駒から見た相対位置 (<see cref="RelativeRange"/> の 1 マス)。前方は相手のいる向き、右は駒から見て前方に向かって右。
    /// 盤の絶対の向きではないので、Player1 と Player2 で盤上のマスは逆になる。
    /// </summary>
    public readonly struct RangeOffset
    {
        /// <summary>前方へのマス数。後ろは負。</summary>
        public int Forward { get; }

        /// <summary>右へのマス数。左は負。</summary>
        public int Right { get; }

        /// <summary>相対位置を作る。</summary>
        /// <param name="forward">前方へのマス数。</param>
        /// <param name="right">右へのマス数。</param>
        public RangeOffset(int forward, int right)
        {
            Forward = forward;
            Right = right;
        }

        /// <summary>駒のマスから見たこの相対位置を、盤の位置に直す 駒からの範囲 (<see cref="RelativeRange"/>、<see cref="RayRange"/>) が共用する</summary>
        /// <param name="origin">駒のマス</param>
        /// <param name="owner">駒の持ち主 前方の向きを決める</param>
        /// <returns>盤の位置 盤の外のこともある</returns>
        internal BoardPosition ToBoard(BoardPosition origin, PlayerSide owner)
        {
            // GetForward は Up / Down のどちらかなので、前方の符号だけ取り出して座標の計算に使う
            // 前方が下向きのとき、前方に向かって右は盤の X が減る向きになる
            var sign = owner.GetForward() == Direction.Up ? 1 : -1;
            return new BoardPosition(origin.X + sign * Right, origin.Y + sign * Forward);
        }
    }
}
