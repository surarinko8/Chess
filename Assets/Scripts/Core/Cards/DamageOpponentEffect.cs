using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「相手の駒にダメージ」(仕様書「カード一覧」の通りがけの一突きの「相手に 2 ダメージ」、#135)
    /// 範囲を持たず、相手の駒にじかに与える ダメージを与えるとき・受けるときのタイミングは通る (docs/decisions/0025)
    /// 攻撃カードのダメージではないので、「次の攻撃 +2」は効かない (タイミングの処理がカードの種類で見分ける、ユーザーの判断、docs/decisions/0028・0037)
    /// </summary>
    public sealed class DamageOpponentEffect : CardEffect
    {
        /// <summary>元のダメージ 1 以上</summary>
        public int Amount { get; }

        /// <summary>ダメージを決めて作る</summary>
        /// <param name="amount">元のダメージ 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき</exception>
        public DamageOpponentEffect(int amount)
        {
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "ダメージは 1 以上");
            }
            Amount = amount;
        }

        /// <summary>相手の駒にダメージを与える</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            RequirePlayer(context);
            context.DealDamage(context.Opponent.Piece, Amount);
        }
    }
}
