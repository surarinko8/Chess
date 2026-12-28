namespace Chess.Core.Timings
{
    /// <summary>
    /// 回復した回数の欄 (<see cref="Cards.CardPlayer.HealCount"/>) を数える処理 (祈りの数珠の「この試合で自分の駒が回復した回数」、#115)
    /// 回復したときは体力が実際に増えたときだけ呼ばれるので、満タンで増えなかった回復は数えない (ユーザーの判断、docs/decisions/0025)
    /// </summary>
    internal sealed class HealCountRule : TimingRule
    {
        /// <summary>回復した駒の持ち主の回数を 1 増やす</summary>
        /// <param name="args">回復した駒と増えた量</param>
        public override void OnHealed(HealedArgs args)
        {
            args.Player.CountHeal();
        }
    }
}
