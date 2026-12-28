using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「この手番に使えるコストを足す」(仕様書「カード一覧」の rook-beacon、docs/decisions/0024)
    /// 1 ターンの量 (Q-03) を超えてよい 使い残した分は、ほかの残りと同じく手番の終わりの決まりに従う
    /// </summary>
    public sealed class AddTurnCostEffect : CardEffect
    {
        /// <summary>足す量 1 以上</summary>
        public int Amount { get; }

        /// <summary>足す量を決めて作る</summary>
        /// <param name="amount">足す量 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき</exception>
        public AddTurnCostEffect(int amount)
        {
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "足す量は 1 以上");
            }
            Amount = amount;
        }

        /// <summary>使ったプレイヤーのコストの残りを増やす</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            RequirePlayer(context).AddCost(Amount);
        }
    }
}
