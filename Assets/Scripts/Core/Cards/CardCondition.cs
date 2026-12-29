using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// カードの効果の条件 (「敵の駒に当たったら」「この手番に自分の駒が移動していれば」など、#108、docs/decisions/0026)
    /// 条件つきの部品 (<see cref="ConditionalEffect"/>) と、条件で足すダメージ (<see cref="BonusDamage"/>) が使う
    /// 条件は場面 (使った人と相手の状態・盤・使うあいだの記録) を読むだけで、状態は変えない 作った後に変わらないので共有してよい
    /// </summary>
    public abstract class CardCondition
    {
        /// <summary>この場面で条件を満たすかを返す 状態は変えない</summary>
        /// <param name="context">使う場面</param>
        /// <returns>満たせば true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の中の場面が要る条件を、駒と盤だけの場面で確かめたとき</exception>
        public abstract bool IsMet(CardContext context);
    }
}
