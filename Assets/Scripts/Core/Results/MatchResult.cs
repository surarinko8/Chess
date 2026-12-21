namespace Chess.Core.Results
{
    /// <summary>勝敗の判定の結果。勝敗と、終わった理由の組。</summary>
    public readonly struct MatchResult
    {
        /// <summary>まだ決着していない結果。</summary>
        public static MatchResult InProgress => new MatchResult(MatchOutcome.InProgress, MatchEndReason.None);

        /// <summary>勝敗。</summary>
        public MatchOutcome Outcome { get; }

        /// <summary>終わった理由。決着していなければ <see cref="MatchEndReason.None"/>。</summary>
        public MatchEndReason Reason { get; }

        /// <summary>試合が終わったか。</summary>
        public bool IsOver => Outcome != MatchOutcome.InProgress;

        /// <summary>勝敗と理由を指定して作る。</summary>
        /// <param name="outcome">勝敗。</param>
        /// <param name="reason">終わった理由。</param>
        public MatchResult(MatchOutcome outcome, MatchEndReason reason)
        {
            Outcome = outcome;
            Reason = reason;
        }

        /// <summary>ログやテストの失敗表示用に "Player1Won (TurnLimit)" の形にする。</summary>
        public override string ToString() => $"{Outcome} ({Reason})";
    }
}
