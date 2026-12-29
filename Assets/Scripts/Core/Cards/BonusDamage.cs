using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 条件を満たすときに量を足すダメージ (風車への突撃の「この手番に自分の駒が移動していれば +2」、#108、docs/decisions/0026)
    /// 元の量は別の決め方で表すので、条件の違う足し方を重ねることもできる
    /// </summary>
    public sealed class BonusDamage : AttackDamage
    {
        /// <summary>条件によらない元の量の決め方</summary>
        public AttackDamage Base { get; }

        /// <summary>足す条件</summary>
        public CardCondition Condition { get; }

        /// <summary>条件を満たしたときに足す量 1 以上</summary>
        public int Bonus { get; }

        /// <summary>元の量・条件・足す量を決めて作る</summary>
        /// <param name="baseDamage">元の量の決め方</param>
        /// <param name="condition">足す条件</param>
        /// <param name="bonus">足す量 1 以上</param>
        /// <exception cref="ArgumentNullException"><paramref name="baseDamage"/> か <paramref name="condition"/> が null のとき</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="bonus"/> が 1 未満のとき</exception>
        public BonusDamage(AttackDamage baseDamage, CardCondition condition, int bonus)
        {
            if (bonus < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(bonus), bonus, "足す量は 1 以上");
            }
            Base = baseDamage ?? throw new ArgumentNullException(nameof(baseDamage));
            Condition = condition ?? throw new ArgumentNullException(nameof(condition));
            Bonus = bonus;
        }

        /// <summary>元の量に、条件を満たしていれば足す量を加えて返す</summary>
        /// <param name="context">使う場面</param>
        /// <returns>ダメージの量</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の中の場面が要る条件を、駒と盤だけの場面で確かめたとき</exception>
        public override int GetAmount(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            var amount = Base.GetAmount(context);
            return Condition.IsMet(context) ? amount + Bonus : amount;
        }
    }
}
