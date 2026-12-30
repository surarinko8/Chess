using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「使った駒の体力を回復する」(docs/design/game-design.md「カードの種類」の回復、docs/decisions/0024)
    /// 回復の上限と戦闘不能の扱いは駒の体力 (PieceHealth) に従う 満タンでも実行できる (上限で切られるだけ、#21 で決定)
    /// 回復量の決め方 (<see cref="AmountRule"/>) は、決まった量のほかに、手札の枚数で決まるもの (野営の鍋、#137) がある
    /// </summary>
    public sealed class HealEffect : CardEffect
    {
        /// <summary>回復量の決め方</summary>
        public HealAmount AmountRule { get; }

        /// <summary>決まった量の回復のときの回復量 手札の枚数などで決まる回復では 0 (使う場面で変わるので <see cref="PreviewAmount"/> で問い合わせる)</summary>
        public int Amount => AmountRule is FixedHeal fixedHeal ? fixedHeal.Amount : 0;

        /// <summary>決まった回復量で作る</summary>
        /// <param name="amount">回復量 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき</exception>
        public HealEffect(int amount)
            : this(new FixedHeal(amount))
        {
        }

        /// <summary>回復量の決め方を渡して作る</summary>
        /// <param name="amount">回復量の決め方</param>
        /// <exception cref="ArgumentNullException"><paramref name="amount"/> が null のとき</exception>
        public HealEffect(HealAmount amount)
        {
            AmountRule = amount ?? throw new ArgumentNullException(nameof(amount));
        }

        /// <summary>実行した場合に実際に回復する量を返す 状態は変えない 回復カードの使う前の問い合わせ (HealCard.PreviewHealAmount) が使う</summary>
        /// <param name="context">使う場面 使うカードはまだ手札にある</param>
        /// <returns>上限で切った後の回復量 満タンか戦闘不能か、回復量が 0 なら 0</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        public int PreviewAmount(CardContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            var amount = AmountRule.GetAmount(context, true);
            // 体力の確かめ (PreviewHeal) は 1 以上しか受け付けないので、回復量が 0 のときは確かめずに 0 とする
            return amount > 0 ? context.User.Health.PreviewHeal(amount) : 0;
        }

        /// <summary>使った駒の体力を回復する</summary>
        /// <param name="context">使う場面 使ったカードはもう手札にない</param>
        protected internal override void Apply(CardContext context)
        {
            var amount = AmountRule.GetAmount(context, false);
            // 手札の枚数で決まる回復は 0 になりうる 体力の回復は 1 以上しか受け付けないので、何もしない
            if (amount <= 0)
            {
                return;
            }
            // 試合の中では回復したときを知らせて回数を数えるので、場面を通して回復する (docs/decisions/0025)
            context.Heal(context.User, amount);
        }
    }
}
