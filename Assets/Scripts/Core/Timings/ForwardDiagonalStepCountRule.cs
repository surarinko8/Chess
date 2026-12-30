using Chess.Core.Board;

namespace Chess.Core.Timings
{
    /// <summary>
    /// この試合で自分の駒が斜め前に 1 マス動いた回数の欄 (<see cref="Cards.CardPlayer.ForwardDiagonalSteps"/>) を数える処理 (ポーンの軸、行軍の刻み目、#120)
    /// 欄 + タイミングの処理の形 (docs/decisions/0025) で、回復した回数 (<see cref="HealCountRule"/>) と同じく既定の一覧に並べる 試合のあいだ戻さない
    /// </summary>
    internal sealed class ForwardDiagonalStepCountRule : TimingRule
    {
        /// <summary>動く前のマスから止まったマスが、動いた駒の持ち主から見て斜め前に 1 マスなら、持ち主の回数を 1 増やす</summary>
        /// <param name="args">動く前のマスと止まったマス</param>
        public override void OnMoveEnd(MoveEndArgs args)
        {
            // 通常の移動もカードによる移動も数えるので (ユーザーの判断、#120)、移動の種類 (args.Kind) では分けない
            // 千鳥足の行軍は 1 回目と 2 回目がそれぞれ移動終了時を通るので、2 回とも数える (docs/decisions/0028)
            // 「自分の駒が動いた回数」なので、この手番の移動の回数 (MoveCountRule) と同じく、動かした人ではなく動いた駒の持ち主に数える
            // 前方は持ち主によって盤の上下が逆なので、縦の差を持ち主の前方の向きにそろえてから比べる
            int forwardSign = args.Mover.Side.GetForward() == Direction.Up ? 1 : -1;
            int forward = (args.Destination.Y - args.From.Y) * forwardSign;
            int sideways = args.Destination.X - args.From.X;
            if (forward == 1 && (sideways == 1 || sideways == -1))
            {
                args.Mover.CountForwardDiagonalStep();
            }
        }
    }
}
