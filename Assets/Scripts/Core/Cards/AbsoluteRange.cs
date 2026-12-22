using System;
using System.Collections.Generic;
using Chess.Core.Board;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 盤の絶対位置で表す攻撃範囲 (中央の列など、docs/decisions/0020)。駒の位置や向きに関わらず同じマスになる。
    /// </summary>
    public sealed class AbsoluteRange : AttackRange
    {
        /// <summary>範囲のマス。作った後に変わらない。</summary>
        private readonly BoardPosition[] _positions;

        /// <summary>マスの一覧から範囲を作る。盤の外のマスを含んでもよい (盤の広さは設定で変わるため、使うときに除く)。</summary>
        /// <param name="positions">マス。</param>
        /// <exception cref="ArgumentNullException"><paramref name="positions"/> が null のとき。</exception>
        public AbsoluteRange(IEnumerable<BoardPosition> positions)
        {
            if (positions == null) throw new ArgumentNullException(nameof(positions));
            _positions = new List<BoardPosition>(positions).ToArray();
        }

        /// <summary>持っているマスをそのまま足す。</summary>
        /// <param name="context">使う場面。</param>
        /// <param name="results">足す先。</param>
        protected override void Collect(CardContext context, List<BoardPosition> results)
        {
            results.AddRange(_positions);
        }
    }
}
