using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// カードで移動する前にいたマスからの相対位置で表す攻撃範囲 (陽動の蹄の「移動する前にいたマスのまわり 8 マス」、#109)
    /// 中心は、前の移動の部品 (<see cref="MoveEffect"/>) が場面に書いた記録 (<see cref="CardContext.MoveOrigin"/>) で、docs/decisions/0026 の 1-A の形
    /// 移動の部品より後ろに並べる 記録がないとき (移動の前、問い合わせなど) は範囲が空になる
    /// 前方は使った駒の持ち主から見た向き (<see cref="RangeOffset"/>)
    /// </summary>
    public sealed class MoveOriginRange : AttackRange
    {
        /// <summary>範囲を作る元の相対位置 作った後に変わらない</summary>
        private readonly RangeOffset[] _offsets;

        /// <summary>相対位置の一覧から範囲を作る</summary>
        /// <param name="offsets">移動する前にいたマスからの相対位置</param>
        /// <exception cref="ArgumentNullException"><paramref name="offsets"/> が null のとき</exception>
        public MoveOriginRange(IEnumerable<RangeOffset> offsets)
        {
            if (offsets == null) throw new ArgumentNullException(nameof(offsets));
            _offsets = new List<RangeOffset>(offsets).ToArray();
        }

        /// <summary>移動する前にいたマスから相対位置を盤の位置に直して足す 記録がなければ何も足さない</summary>
        /// <param name="context">使う場面</param>
        /// <param name="results">足す先</param>
        protected override void Collect(CardContext context, List<BoardPosition> results)
        {
            if (!context.MoveOrigin.HasValue)
            {
                return;
            }
            var origin = context.MoveOrigin.Value;
            foreach (var offset in _offsets)
            {
                results.Add(offset.ToBoard(origin, context.User.Owner));
            }
        }
    }
}
