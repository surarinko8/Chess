using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Core.Timings
{
    /// <summary>
    /// この試合で自分の駒が斜め前に 1 マス動いた回数の欄 (<see cref="Cards.CardPlayer.ForwardDiagonalSteps"/>) を数える処理 (ポーンの軸、行軍の刻み目、#120)
    /// 数えるのはポーンの駒だけ (ユーザーの判断、#120)
    /// 欄 + タイミングの処理の形 (docs/decisions/0025) で、回復した回数 (<see cref="HealCountRule"/>) と同じく既定の一覧に並べる 試合のあいだ戻さない
    /// この手番の回数 (<see cref="Cards.CardPlayer.ForwardDiagonalStepsThisTurn"/>、槍の隊列、#136) も同じ数え方で数え、こちらは自分のターン開始時に戻す
    /// </summary>
    internal sealed class ForwardDiagonalStepCountRule : TimingRule
    {
        /// <summary>動いた駒がポーンで、動く前のマスから止まったマスが持ち主から見て斜め前に 1 マスなら、持ち主の回数を 1 増やす</summary>
        /// <param name="args">動いた駒と、動く前のマスと止まったマス</param>
        public override void OnMoveEnd(MoveEndArgs args)
        {
            // 斜め前に動いた回数はポーンのデッキの軸なので、ほかの駒では数える意味がない (ユーザーの判断、#120)
            if (args.Piece.Kind != PieceKind.Pawn)
            {
                return;
            }
            // 通常の移動もカードによる移動も数えるので (ユーザーの判断、#120)、移動の種類 (args.Kind) では分けない
            // 千鳥足の行軍は 1 回目と 2 回目がそれぞれ移動終了時を通るので、2 回とも数える (docs/decisions/0028)
            // だれが動かしても (相手のカードで動かされても) 動いた駒の持ち主に数える (ユーザーの判断、#120) この手番の移動の回数 (MoveCountRule) と同じ
            // 前方は持ち主によって盤の上下が逆なので、縦の差を持ち主の前方の向きにそろえてから比べる
            int forwardSign = args.Mover.Side.GetForward() == Direction.Up ? 1 : -1;
            int forward = (args.Destination.Y - args.From.Y) * forwardSign;
            int sideways = args.Destination.X - args.From.X;
            if (forward == 1 && (sideways == 1 || sideways == -1))
            {
                args.Mover.CountForwardDiagonalStep();
            }
        }

        /// <summary>手番を始める人の「この手番の回数」(槍の隊列、#136) を 0 に戻す 試合のあいだの回数は戻さない</summary>
        /// <param name="args">手番を始めるプレイヤー</param>
        public override void OnTurnStart(TurnTimingArgs args)
        {
            args.Player.ResetForwardDiagonalStepsThisTurn();
        }
    }
}
