using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 使った駒からの相対位置で表す攻撃範囲 (前方 2 マスなど、docs/decisions/0020)。
    /// 前方は相手のいる向き (<see cref="PlayerSideExtensions.GetForward"/>) で、Player1 と Player2 で盤上の向きが逆になる。
    /// 右は駒から前方に向かって右なので、Player2 では盤の X が減る向きになる (向かい合った 2 人が同じ形の範囲を持てる)。
    /// </summary>
    public sealed class RelativeRange : AttackRange
    {
        /// <summary>範囲を作る元の相対位置。作った後に変わらない。</summary>
        private readonly RangeOffset[] _offsets;

        /// <summary>相対位置の一覧から範囲を作る。</summary>
        /// <param name="offsets">相対位置。</param>
        /// <exception cref="ArgumentNullException"><paramref name="offsets"/> が null のとき。</exception>
        public RelativeRange(IEnumerable<RangeOffset> offsets)
        {
            if (offsets == null) throw new ArgumentNullException(nameof(offsets));
            _offsets = new List<RangeOffset>(offsets).ToArray();
        }

        /// <summary>駒の位置から相対位置を盤の位置に直して足す。駒が盤上にないときは何も足さない。</summary>
        /// <param name="context">使う場面。</param>
        /// <param name="results">足す先。</param>
        protected override void Collect(CardContext context, List<BoardPosition> results)
        {
            if (!context.Board.TryGetPosition(context.User, out var origin))
            {
                return;
            }
            // GetForward は Up / Down のどちらかなので、前方の符号だけ取り出して座標の計算に使う。
            var sign = context.User.Owner.GetForward() == Direction.Up ? 1 : -1;
            foreach (var offset in _offsets)
            {
                // 前方が下向きのとき、前方に向かって右は盤の X が減る向きになる。
                results.Add(new BoardPosition(origin.X + sign * offset.Right, origin.Y + sign * offset.Forward));
            }
        }
    }
}
