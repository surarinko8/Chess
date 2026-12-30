using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「次の自分の手番に使えるコスト +」(宝物庫の扉、#110) を働かせる処理 (docs/decisions/0025、0030)
    /// 欄は使った人の <see cref="LastingEffects.NextTurnCostBonus"/> 使った人の次のターン開始時に足して 0 に戻す
    /// </summary>
    internal sealed class NextTurnCostBonusRule : TimingRule
    {
        /// <summary>手番を始める人の欄の分だけ、この手番に使えるコストを足す</summary>
        /// <param name="args">手番を始めるプレイヤー</param>
        public override void OnTurnStart(TurnTimingArgs args)
        {
            // ターン開始時はコストの補充 (ナイトの持ち越しを含む) のあとなので、補充した量に足される (docs/decisions/0025)
            // 1 ターンの量 (Q-03) を超えてよいのは、狼煙台の「この手番に使えるコスト +2」と同じ (docs/decisions/0024)
            var bonus = args.Player.LastingEffects.TakeNextTurnCostBonus();
            if (bonus > 0)
            {
                args.Player.AddCost(bonus);
            }
        }
    }
}
