using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「自分の駒にダメージ」(仕様書「カード一覧」の rook-beacon、docs/decisions/0024)
    /// 使った駒の体力を減らす 0 になれば、ほかのダメージと同じく試合の勝敗に数える (Match.Result は体力から読む)
    /// </summary>
    public sealed class SelfDamageEffect : CardEffect
    {
        /// <summary>ダメージ 1 以上</summary>
        public int Amount { get; }

        /// <summary>ダメージを決めて作る</summary>
        /// <param name="amount">ダメージ 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき</exception>
        public SelfDamageEffect(int amount)
        {
            // 体力のダメージ (PieceHealth.Damage) は 1 以上しか受け付けないので、使うときではなく作るときに止める
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "ダメージは 1 以上");
            }
            Amount = amount;
        }

        /// <summary>使った駒にダメージを与える</summary>
        /// <param name="context">使う場面</param>
        protected internal override void Apply(CardContext context)
        {
            // 自分へのダメージも、ダメージを与えるとき・受けるときの両方を通す (ユーザーの判断、docs/decisions/0025)
            context.DealDamage(context.User, Amount);
        }
    }
}
