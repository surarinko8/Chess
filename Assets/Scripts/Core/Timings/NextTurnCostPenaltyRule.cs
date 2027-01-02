using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「次の自分の手番に使えるコスト -」(借り物の時間の自分の分・王の関所の相手の分、不利な効果、#136) を働かせる処理 (docs/decisions/0025、0030)
    /// 欄はかけられた人の <see cref="LastingEffects.NextTurnCostPenalty"/> その人の次のターン開始時に引いて 0 に戻す
    /// </summary>
    internal sealed class NextTurnCostPenaltyRule : TimingRule
    {
        /// <summary>手番を始める人の欄の分だけ、この手番に使えるコストを引く 0 より下にはしない</summary>
        /// <param name="args">手番を始めるプレイヤー</param>
        public override void OnTurnStart(TurnTimingArgs args)
        {
            // 既定の一覧で宝物庫の扉・王の関所の「+」(NextTurnCostBonusRule) より後ろに並べ、補充 (ナイトの持ち越しを含む) と「+」を足し終えてから引く
            // 量は途中で切らず全部終わってから 0 で切る決まり (docs/decisions/0025 の 2-A) なので、足してから引いて最後に 0 で止めると、足し引きした合計を 0 で切ったのと同じになる
            var penalty = args.Player.LastingEffects.TakeNextTurnCostPenalty();
            if (penalty > 0)
            {
                args.Player.ReduceCost(penalty);
            }
        }
    }
}
