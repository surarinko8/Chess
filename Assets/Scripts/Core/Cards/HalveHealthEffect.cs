namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「自分の駒の体力を半分 (切り捨て) にする」(王の賭け、#136)
    /// ダメージではない (ユーザーの判断、#136) ので、場面のダメージ (<see cref="CardContext.DealDamage"/>) を通さず、ダメージを与えるとき・受けるときの効果 (祝福の鐘など) は効かない
    /// 1 より下にはせず、勝敗で比べる一番低くなった体力には記録する (<see cref="Health.PieceHealth.Halve"/>)
    /// </summary>
    public sealed class HalveHealthEffect : CardEffect
    {
        /// <summary>使った駒の体力を半分にする</summary>
        /// <param name="context">使う場面</param>
        protected internal override void Apply(CardContext context)
        {
            context.User.Health.Halve();
        }
    }
}
