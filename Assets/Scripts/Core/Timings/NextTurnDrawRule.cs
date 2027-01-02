using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「次の自分の手番の始めにカードを引く」(狼煙、#136) を働かせる処理 (docs/decisions/0025、0030)
    /// 欄は使った人の <see cref="LastingEffects.NextTurnDraw"/> 使った人の次のターン開始時に引いて 0 に戻す
    /// </summary>
    internal sealed class NextTurnDrawRule : TimingRule
    {
        /// <summary>手番を始める人が欄の枚数だけ引く 手札の上限で引けなかった分は残さない</summary>
        /// <param name="args">手番を始めるプレイヤー</param>
        public override void OnTurnStart(TurnTimingArgs args)
        {
            // カードの効果で引くので、ドローのコストを払わず、手番のドローの回数にも数えない (docs/decisions/0024)
            // 効果で引くドローとしてドロー時を 1 枚ごとに通る (DrawByEffect、docs/decisions/0025) ドローの回数はコストの補充と同じときに 0 に戻してあるので、このあとの 1 枚目は 1 コスト
            var count = args.Player.LastingEffects.TakeNextTurnDraw();
            if (count > 0)
            {
                args.Player.DrawByEffect(count);
            }
        }
    }
}
