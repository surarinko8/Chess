using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 回復カード (docs/design/game-design.md「カードの種類」の回復、docs/decisions/0018)。種類は <see cref="CardKind.Heal"/> に決まる。
    /// 使った駒の体力を <see cref="Amount"/> だけ回復する。回復の上限と戦闘不能の扱いは駒の体力 (PieceHealth) に従う。
    /// 体力が満タンでも使える (上限で切られるだけ)。満タンで効果がないことは、画面 (#26) が注意書きを出せるよう
    /// <see cref="HasNoEffect"/> で使う前に問い合わせられる。
    /// 各駒の具体的な回復カードは、名前と値を変えたこのクラスのインスタンスとして作れる (#13)。
    /// 継承したクラスは使える条件 (<see cref="CanApply"/>) だけを足せ、効果 (Apply) は上書きできない。
    /// </summary>
    public class HealCard : Card
    {
        /// <summary>回復量。1 以上。</summary>
        public int Amount { get; }

        /// <summary>回復カードを作る。</summary>
        /// <param name="name">名前。</param>
        /// <param name="cost">使うときのコスト。0 以上。</param>
        /// <param name="deckType">デッキタイプ。</param>
        /// <param name="amount">回復量。1 以上。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が 1 未満のとき (ほかは <see cref="Card"/> と同じ)。</exception>
        public HealCard(string name, int cost, DeckType deckType, int amount)
            : base(name, CardKind.Heal, cost, deckType)
        {
            // 体力の回復 (PieceHealth.Heal) は 1 以上しか受け付けないので、使うときではなく作るときに止める。
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "回復量は 1 以上。");
            }
            Amount = amount;
        }

        /// <summary>いつでも使える。体力が満タンでも使えることは #21 で決定 (上限で切られるだけ)。</summary>
        /// <param name="context">使う場面。</param>
        /// <returns>常に true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき。</exception>
        public override bool CanApply(CardContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            return true;
        }

        /// <summary>使った場合に実際に回復する量を返す。状態は変えない。</summary>
        /// <param name="context">使う場面。</param>
        /// <returns>上限で切った後の回復量。満タンか戦闘不能なら 0。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき。</exception>
        public int PreviewHealAmount(CardContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            return context.User.Health.PreviewHeal(Amount);
        }

        /// <summary>使っても体力が変わらない (満タンか戦闘不能) かを返す。画面 (#26) が注意書きを出すのに使う。</summary>
        /// <param name="context">使う場面。</param>
        /// <returns>回復する量が 0 なら true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき。</exception>
        public bool HasNoEffect(CardContext context)
        {
            return PreviewHealAmount(context) == 0;
        }

        /// <summary>
        /// 使った駒の体力を回復する。継承したクラスが上書きすると <see cref="PreviewHealAmount"/> / <see cref="HasNoEffect"/> と
        /// 実際の効果がずれるので sealed にしている。継承では <see cref="CanApply"/> (使える条件) だけを足せる。
        /// </summary>
        /// <param name="context">使う場面。</param>
        protected internal sealed override void Apply(CardContext context)
        {
            context.User.Health.Heal(Amount);
        }
    }
}
