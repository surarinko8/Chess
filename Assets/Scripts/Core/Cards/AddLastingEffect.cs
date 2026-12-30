using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「しばらく続く効果をかける」(仕様書「カード一覧」の大弩の巻き上げ・霧の帳など、#110、docs/decisions/0024 の 2-A、0030)
    /// 欄 (<see cref="LastingEffects"/>) に書くだけで、効果を働かせるのはタイミングの既定の処理 (docs/decisions/0025)
    /// だれの欄に書くかは <see cref="Target"/> で決める 重ねがけできるかは種類で決まる (<see cref="LastingEffects.IsStackable"/>)
    /// </summary>
    public sealed class AddLastingEffect : CardEffect
    {
        /// <summary>かける効果の種類</summary>
        public LastingEffectKind Kind { get; }

        /// <summary>量 1 以上</summary>
        public int Amount { get; }

        /// <summary>だれにかけるか</summary>
        public LastingEffectTarget Target { get; }

        /// <summary>種類と量とかける相手を決めて作る</summary>
        /// <param name="kind">かける効果の種類</param>
        /// <param name="amount">量 1 以上 (鉛の足枷は 1 マスあたりのコスト)</param>
        /// <param name="target">だれにかけるか</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> か <paramref name="target"/> が定義されていない値のとき、<paramref name="amount"/> が 1 未満のとき</exception>
        public AddLastingEffect(LastingEffectKind kind, int amount, LastingEffectTarget target)
        {
            if (!Enum.IsDefined(typeof(LastingEffectKind), kind))
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "定義されていない種類");
            }
            if (amount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "量は 1 以上");
            }
            if (!Enum.IsDefined(typeof(LastingEffectTarget), target))
            {
                throw new ArgumentOutOfRangeException(nameof(target), target, "定義されていないかける相手");
            }
            Kind = kind;
            Amount = amount;
            Target = target;
        }

        /// <summary>かける相手の欄に書く</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            var player = RequirePlayer(context);
            var target = Target == LastingEffectTarget.Opponent ? context.Opponent : player;
            target.LastingEffects.Add(Kind, Amount);
        }
    }
}
