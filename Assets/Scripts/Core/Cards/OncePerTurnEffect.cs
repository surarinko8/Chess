using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 部品「このカードは1回の手番に1枚だけ使える」(仕様書「カード一覧」の rook-beacon など、docs/decisions/0024)
    /// 効果は持たず、使える条件だけを足す 同じ手番に同じカードを既に使っていれば、カードは使えない (コストも払わず手札も変わらない)
    /// 条件も部品の並びに入れることで、画面 (#26) は <see cref="Card.CanApply"/> だけで使えるカードを見分けられる
    /// </summary>
    public sealed class OncePerTurnEffect : CardEffect
    {
        /// <summary>今の手番でこのカードをまだ使っていなければ true</summary>
        /// <param name="context">使う場面</param>
        /// <returns>使えるなら true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        public override bool CanApply(CardContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            // 使う記録は払って捨て札に置いたときに付くので、確かめる時点 (払う前) では今使おうとしている 1 枚は数えていない
            return !RequirePlayer(context).HasUsedThisTurn(context.Card);
        }

        /// <summary>何もしない (条件だけの部品)</summary>
        /// <param name="context">使う場面</param>
        protected internal override void Apply(CardContext context)
        {
        }
    }
}
