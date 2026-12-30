using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「自分にかかっている不利な効果 (デバフ) を、だれがかけたかに関係なくすべて消す」(仕様書「カード一覧」の清めの香炉、#110、docs/decisions/0030)
    /// 消すのは不利な種類 (<see cref="LastingEffects.IsDebuff"/>) だけで、有利な効果 (祝福の鐘のダメージ -1 など) は残す (ユーザーの判断)
    /// 消すものがなくても実行できる (効果が何も起きないとわかっているカードも使える、ユーザーの判断、docs/decisions/0024)
    /// </summary>
    public sealed class CleanseEffect : CardEffect
    {
        /// <summary>使った人の欄から、不利な効果を消す</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            RequirePlayer(context).LastingEffects.ClearDebuffs();
        }
    }
}
