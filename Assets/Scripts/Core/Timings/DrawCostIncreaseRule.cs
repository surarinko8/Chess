using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「ドローのコストが 1 枚ごとに +」(霧の帳・霧の退き、不利な効果、重なる、#110・#135) を働かせ、期限で戻す処理 (docs/decisions/0025、0030)
    /// 欄は引く人の <see cref="LastingEffects.DrawCostIncrease"/> 相手が使った手番に書かれ、引く人の次の手番が終わると 0 に戻す
    /// </summary>
    internal sealed class DrawCostIncreaseRule : TimingRule
    {
        /// <summary>コストを払う通常のドローなら、引く人の欄の分だけコストを足す (効果で引くときはコストを払わないので変えない)</summary>
        /// <param name="args">ドロー</param>
        public override void OnDraw(DrawArgs args)
        {
            if (args.Kind == DrawKind.Normal)
            {
                args.Cost += args.Player.LastingEffects.DrawCostIncrease;
            }
        }

        /// <summary>手番を終える人の欄を戻す (「相手の次の手番」の期限 相手が使った手番のあと、最初に終わる自分の手番)</summary>
        /// <param name="args">手番を終えるプレイヤー</param>
        public override void OnTurnEnd(TurnTimingArgs args)
        {
            args.Player.LastingEffects.Clear(LastingEffectKind.DrawCostIncrease);
        }
    }
}
