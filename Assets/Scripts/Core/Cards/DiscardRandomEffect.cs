using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「相手の手札からランダムに 1 枚を捨て札にする」(仕様書「カード一覧」の鴉の密書、#110)
    /// 選ぶのに使う乱数は、試合が注入して場面に入れたもの (乱数は注入する決まり、docs/architecture.md)
    /// 相手の手札が空でも実行でき、何も起きない (効果が何も起きないとわかっているカードも使える、ユーザーの判断、docs/decisions/0024)
    /// </summary>
    public sealed class DiscardRandomEffect : CardEffect
    {
        /// <summary>相手の手札から乱数で 1 枚選び、捨て札に置く</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">試合の外の場面 (相手と乱数を持たない場面) のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            RequirePlayer(context);
            var random = context.Random ?? throw new InvalidOperationException("この部品は試合の中の場面 (乱数を持つ CardContext) でだけ使える");
            context.Opponent.DiscardRandomFromHand(random);
        }
    }
}
