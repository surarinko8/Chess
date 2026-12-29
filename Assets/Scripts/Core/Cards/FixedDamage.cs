using System;

namespace Chess.Core.Cards
{
    /// <summary>決まった量のダメージ (ほとんどの攻撃カード、#108、docs/decisions/0026)</summary>
    public sealed class FixedDamage : AttackDamage
    {
        /// <summary>ダメージの量 1 以上</summary>
        public int Amount { get; }

        /// <summary>量を決めて作る</summary>
        /// <param name="amount">ダメージの量 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき</exception>
        public FixedDamage(int amount)
        {
            // 体力のダメージ (PieceHealth.Damage) は 1 以上しか受け付けないので、使うときではなく作るときに止める
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "ダメージは 1 以上");
            }
            Amount = amount;
        }

        /// <summary>決まった量を返す</summary>
        /// <param name="context">使う場面</param>
        /// <returns>ダメージの量</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        public override int GetAmount(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            return Amount;
        }
    }
}
