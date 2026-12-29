namespace Chess.Core.Timings
{
    /// <summary>
    /// この手番に移動した回数の欄 (<see cref="Cards.CardPlayer.MovesThisTurn"/>) を数えて戻す処理 (風車への突撃の「この手番に自分の駒が移動していれば」、#108)
    /// 欄 + タイミングの処理の形 (docs/decisions/0025) で、回復した回数 (<see cref="HealCountRule"/>) と同じく既定の一覧に並べる (docs/decisions/0026)
    /// </summary>
    internal sealed class MoveCountRule : TimingRule
    {
        /// <summary>動いた駒の持ち主の回数を 1 増やす</summary>
        /// <param name="args">止まったマスと移動の種類</param>
        public override void OnMoveEnd(MoveEndArgs args)
        {
            // 通常の移動もカードによる移動も数えるので (ユーザーの判断、#108)、移動の種類 (args.Kind) では分けない
            args.Mover.CountMove();
        }

        /// <summary>手番を始める人の回数を 0 に戻す</summary>
        /// <param name="args">手番を始めるプレイヤー</param>
        public override void OnTurnStart(TurnTimingArgs args)
        {
            args.Player.ResetMoves();
        }
    }
}
