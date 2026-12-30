using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「この手番、通常の移動にだけ使えるコストを得る」(仕様書「カード一覧」の追い風、#135、docs/decisions/0037)
    /// 共用のコストとは別の「移動にだけ使える残り」(<see cref="CardPlayer.MoveOnlyCost"/>) に足す 通常の移動は先にこの残りから払い、手番の終わりに 0 に戻る
    /// </summary>
    public sealed class AddMoveOnlyCostEffect : CardEffect
    {
        /// <summary>足す量 1 以上</summary>
        public int Amount { get; }

        /// <summary>足す量を決めて作る</summary>
        /// <param name="amount">足す量 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき</exception>
        public AddMoveOnlyCostEffect(int amount)
        {
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "足す量は 1 以上");
            }
            Amount = amount;
        }

        /// <summary>使ったプレイヤーの、移動にだけ使える残りを増やす</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            RequirePlayer(context).AddMoveOnlyCost(Amount);
        }
    }
}
