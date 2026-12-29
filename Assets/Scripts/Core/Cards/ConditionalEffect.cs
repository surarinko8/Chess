using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「条件を満たすときだけ、中の部品を実行する」(祈りの灯火の「敵の駒に当たったら回復」、#108、docs/decisions/0026)
    /// 前の部品の結果を読む条件 (<see cref="HitEnemyCondition"/> など) と組み合わせ、カードの並びを平らなまま「〜したら〜する」を表す
    /// </summary>
    public sealed class ConditionalEffect : CardEffect
    {
        /// <summary>中の部品を実行する条件</summary>
        public CardCondition Condition { get; }

        /// <summary>条件を満たしたときに実行する部品</summary>
        public CardEffect Effect { get; }

        /// <summary>条件と中の部品を決めて作る</summary>
        /// <param name="condition">条件</param>
        /// <param name="effect">条件を満たしたときに実行する部品</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        public ConditionalEffect(CardCondition condition, CardEffect effect)
        {
            Condition = condition ?? throw new ArgumentNullException(nameof(condition));
            Effect = effect ?? throw new ArgumentNullException(nameof(effect));
        }

        /// <summary>条件を満たし、中の部品が実行できるときだけ中の部品を実行する</summary>
        /// <param name="context">使う場面</param>
        protected internal override void Apply(CardContext context)
        {
            // 使えるか (CanApply) は使う前に確かめるが、条件は前の部品の結果で決まるので使う前にはわからない
            // そのため使えるかには中の部品を数えず (基底の既定でいつも true)、実行するときに中の部品が実行できるかを確かめる
            if (Condition.IsMet(context) && Effect.CanApply(context))
            {
                Effect.Apply(context);
            }
        }
    }
}
