using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「使った駒の体力を回復する」(docs/design/game-design.md「カードの種類」の回復、docs/decisions/0024)
    /// 回復の上限と戦闘不能の扱いは駒の体力 (PieceHealth) に従う 満タンでも実行できる (上限で切られるだけ、#21 で決定)
    /// </summary>
    public sealed class HealEffect : CardEffect
    {
        /// <summary>回復量 1 以上</summary>
        public int Amount { get; }

        /// <summary>回復量を決めて作る</summary>
        /// <param name="amount">回復量 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき</exception>
        public HealEffect(int amount)
        {
            // 体力の回復 (PieceHealth.Heal) は 1 以上しか受け付けないので、使うときではなく作るときに止める
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "回復量は 1 以上");
            }
            Amount = amount;
        }

        /// <summary>実行した場合に実際に回復する量を返す 状態は変えない 回復カードの使う前の問い合わせ (HealCard.PreviewHealAmount) が使う</summary>
        /// <param name="context">使う場面</param>
        /// <returns>上限で切った後の回復量 満タンか戦闘不能なら 0</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        public int PreviewAmount(CardContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            return context.User.Health.PreviewHeal(Amount);
        }

        /// <summary>使った駒の体力を回復する</summary>
        /// <param name="context">使う場面</param>
        protected internal override void Apply(CardContext context)
        {
            // 試合の中では回復したときを知らせて回数を数えるので、場面を通して回復する (docs/decisions/0025)
            context.Heal(context.User, Amount);
        }
    }
}
