namespace Chess.Core.Cards
{
    /// <summary>
    /// 回復の部品 (<see cref="HealEffect"/>) が回復する量の決め方 (#137) 攻撃の <see cref="AttackDamage"/> と同じ考え方
    /// 決まった値 (<see cref="FixedHeal"/>) のほかに、使う場面で変わる量 (<see cref="HandCountHeal"/>、野営の鍋) を表す
    /// 決め方は作った後に変わらないので、複数のカードで共有してよい
    /// </summary>
    public abstract class HealAmount
    {
        /// <summary>
        /// この場面での回復量 (上限で切る前) を返す 状態は変えない
        /// 使うカードが手札にあるかで答えが変わる決め方があるので、使う前の問い合わせと、払ったあとの効果で区別して呼ぶ
        /// </summary>
        /// <param name="context">使う場面</param>
        /// <param name="cardInHand">使うカードがまだ手札にあるか (使う前の問い合わせなら true、コストを払って捨て札に置いたあとなら false)</param>
        /// <returns>回復量 0 以上 0 なら回復しない</returns>
        /// <exception cref="System.ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="System.InvalidOperationException">試合の中の場面が要る決め方を、駒と盤だけの場面で呼んだとき</exception>
        public abstract int GetAmount(CardContext context, bool cardInHand);
    }
}
