namespace Chess.Core.Timings
{
    /// <summary>
    /// 手番の中の通常の移動の回数と、移動で払ったコストの欄 (<see cref="Cards.CardPlayer.NormalMovesThisTurn"/>、<see cref="Cards.CardPlayer.MoveCostThisTurn"/>) を数えて戻す処理
    /// (鎖の一閃・足音の代償の「直前の相手の手番」、#120、docs/decisions/0032) 欄 + タイミングの処理の形 (docs/decisions/0025) で既定の一覧に並べる
    /// カードとドローで払ったコストは、手番のコストが数える払った合計から移動の分を引いて出す (<see cref="Cards.CardPlayer.CardAndDrawCostThisTurn"/>) ので、ここでは数えない
    /// </summary>
    internal sealed class TurnSpendingCountRule : TimingRule
    {
        /// <summary>通常の移動なら、動かした人 (手番の人) の回数と払ったコストを足す</summary>
        /// <param name="args">移動の種類と払ったコスト</param>
        public override void OnMoveEnd(MoveEndArgs args)
        {
            // 数えるのは手番の人の通常の移動だけ カードによる移動はコストを払わず、「通常の移動」でもない (ユーザーの判断、#120)
            // 払ったコストは移動開始時の処理 (鉛の足枷など) で変わったあとの値 (実際に払った量、ユーザーの判断、#120)
            // 追い風の「移動にだけ使える残り」から払った分は入っていない (使ったコストに数えない、ユーザーの判断、docs/decisions/0037)
            if (args.Kind == MoveKind.Normal)
            {
                args.Actor.CountNormalMove(args.PaidCost);
            }
        }

        /// <summary>手番を始める人の回数と移動のコストを 0 に戻す 相手の手番のあいだは残し、相手から「直前の手番の値」として読めるようにする</summary>
        /// <param name="args">手番を始めるプレイヤー</param>
        public override void OnTurnStart(TurnTimingArgs args)
        {
            args.Player.ResetNormalMoves();
        }
    }
}
