using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 攻撃の部品 (<see cref="AttackEffect"/>) が与えるダメージの決め方 (#108、docs/decisions/0026)
    /// 決まった値 (<see cref="FixedDamage"/>) のほかに、条件で足す (<see cref="BonusDamage"/>、風車への突撃) など、使う場面で変わる量を表す
    /// ここで決めるのはタイミングを通る前の元の量で、ダメージを与えるとき・受けるときの処理がそのあとで変える (docs/decisions/0025)
    /// 決め方は作った後に変わらないので、複数のカードで共有してよい
    /// </summary>
    public abstract class AttackDamage
    {
        /// <summary>
        /// この場面での元のダメージの量を返す 状態は変えない 1 回の使用で 1 度だけ呼び、範囲のすべての駒に同じ量を与える
        /// 画面が使う前のダメージを見せるのにも使う
        /// </summary>
        /// <param name="context">使う場面</param>
        /// <returns>元のダメージの量 0 以上 0 でもダメージを与えるとき・受けるときは通る (#120)</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の中の場面が要る決め方を、駒と盤だけの場面で呼んだとき</exception>
        public abstract int GetAmount(CardContext context);
    }
}
