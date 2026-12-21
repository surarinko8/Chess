using System;
using Chess.Core.Health;

namespace Chess.Core.Results
{
    /// <summary>
    /// 両者の駒の体力から勝敗を判定する (docs/design/game-design.md「勝敗」、#8・#23)。状態を持たず、呼ぶたびに今の体力から決める。
    /// <list type="bullet">
    /// <item>体力が 0 になった駒の負け。両方同時に 0 なら引き分け。打ち切りと重なってもこちらを優先する。</item>
    /// <item>打ち切りのときは、試合中の体力の最低値 (<see cref="PieceHealth.Lowest"/>) を比べ、相手をより低くまで削った方の勝ち。同じなら引き分け。</item>
    /// </list>
    /// </summary>
    public static class MatchJudge
    {
        /// <summary>今の体力と打ち切りかどうかから勝敗を判定する。</summary>
        /// <param name="player1">1P の駒の体力。</param>
        /// <param name="player2">2P の駒の体力。</param>
        /// <param name="turnLimitReached">打ち切りのターン数の最後の手番を終えたか (TurnOrder.IsFinished)。</param>
        /// <returns>判定の結果。決着していなければ <see cref="MatchResult.InProgress"/>。</returns>
        /// <exception cref="ArgumentNullException">体力が null のとき。</exception>
        public static MatchResult Judge(PieceHealth player1, PieceHealth player2, bool turnLimitReached)
        {
            if (player1 == null) throw new ArgumentNullException(nameof(player1));
            if (player2 == null) throw new ArgumentNullException(nameof(player2));

            if (player1.IsDefeated || player2.IsDefeated)
            {
                return new MatchResult(Compare(player1.IsDefeated, player2.IsDefeated), MatchEndReason.PieceDefeated);
            }
            if (!turnLimitReached)
            {
                return MatchResult.InProgress;
            }
            // 最低値が低い方が、より削られた側。相手をより低くまで削った方 (= 最低値が高い方) の勝ち。
            return new MatchResult(Compare(player1.Lowest < player2.Lowest, player2.Lowest < player1.Lowest), MatchEndReason.TurnLimit);
        }

        /// <summary>それぞれが負けの条件を満たすかから勝敗を決める。両方なら引き分け、どちらでもなければ引き分け。</summary>
        /// <param name="player1Loses">1P が負けの条件を満たすか。</param>
        /// <param name="player2Loses">2P が負けの条件を満たすか。</param>
        /// <returns>勝敗。</returns>
        private static MatchOutcome Compare(bool player1Loses, bool player2Loses)
        {
            if (player1Loses == player2Loses)
            {
                return MatchOutcome.Draw;
            }
            return player1Loses ? MatchOutcome.Player2Won : MatchOutcome.Player1Won;
        }
    }
}
