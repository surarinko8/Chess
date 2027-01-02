using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 部品「このカードは 1 試合に 1 枚だけ使える」(王の賭けの「この効果は1試合に1回だけ」、#136) 数えるのはプレイヤーごと (各プレイヤーが 1 枚ずつ、ユーザーの判断)
    /// 2 枚目は使えない (コストも払わず手札も変わらない、ユーザーの判断、#136) 1 回の手番に 1 枚だけ (<see cref="OncePerTurnEffect"/>) と同じく、条件を部品の並びに入れて <see cref="Card.CanApply"/> で見分けられるようにする
    /// 使ったことは、効果を与えるときにこの部品が使った人の状態 (<see cref="CardPlayer.HasUsedOncePerMatch"/>) に記録する
    /// </summary>
    public sealed class OncePerMatchEffect : CardEffect
    {
        /// <summary>この試合でこのカードをまだ使っていなければ true</summary>
        /// <param name="context">使う場面</param>
        /// <returns>使えるなら true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        public override bool CanApply(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            return !RequirePlayer(context).HasUsedOncePerMatch(context.Card);
        }

        /// <summary>このカードを使ったと記録する</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            RequirePlayer(context).RecordOncePerMatchUse(context.Card);
        }
    }
}
