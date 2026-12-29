using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 条件「このカードの攻撃が敵の駒に当たった」(祈りの灯火、#108、docs/decisions/0026)
    /// 前の攻撃の部品が書いた場面の記録 (<see cref="CardContext.HasHitEnemy"/>) を読むので、攻撃の部品より後ろに並べる
    /// 当たったとは、範囲に敵の駒がいてダメージの対象になったこと タイミングでダメージが 0 に減っても当たったとみなす (ユーザーの判断、#108)
    /// </summary>
    public sealed class HitEnemyCondition : CardCondition
    {
        /// <summary>場面の記録で、敵の駒に当たったかを返す</summary>
        /// <param name="context">使う場面</param>
        /// <returns>当たっていれば true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        public override bool IsMet(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            return context.HasHitEnemy;
        }
    }
}
