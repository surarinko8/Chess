using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 次の手番から効く続く効果 (落とし穴・毒の薔薇の「罠に止まった人のその次の手番」、#134) を、持ち主の手番の始めに効かせ始める処理 (docs/decisions/0025、0030)
    /// 罠に止まった手番の残りには効かせないため、発動したときは「次の手番から効く分」として欄に書き、ここで効いている分に移す (ユーザーの判断、#134)
    /// </summary>
    internal sealed class PendingLastingEffectRule : TimingRule
    {
        /// <summary>手番を始める人の、次の手番から効く分を効かせ始める</summary>
        /// <param name="args">手番を始めるプレイヤー</param>
        public override void OnTurnStart(TurnTimingArgs args)
        {
            args.Player.LastingEffects.ActivatePending();
        }
    }
}
