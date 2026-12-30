using System;

namespace Chess.Core.Cards
{
    /// <summary>決まった量の回復 (ほとんどの回復カード、#137)</summary>
    public sealed class FixedHeal : HealAmount
    {
        /// <summary>回復量 1 以上</summary>
        public int Amount { get; }

        /// <summary>量を決めて作る</summary>
        /// <param name="amount">回復量 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき</exception>
        public FixedHeal(int amount)
        {
            // 体力の回復 (PieceHealth.Heal) は 1 以上しか受け付けないので、使うときではなく作るときに止める
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "回復量は 1 以上");
            }
            Amount = amount;
        }

        /// <summary>決まった量を返す</summary>
        /// <param name="context">使う場面</param>
        /// <param name="cardInHand">使うカードが手札にあるか 量は変わらない</param>
        /// <returns>回復量</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        public override int GetAmount(CardContext context, bool cardInHand)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            return Amount;
        }
    }
}
