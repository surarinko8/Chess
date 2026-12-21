namespace Chess.Core.Results
{
    /// <summary>試合の勝敗 (docs/design/game-design.md「勝敗」)。</summary>
    public enum MatchOutcome
    {
        /// <summary>まだ決着していない。</summary>
        InProgress,

        /// <summary>1P の勝ち。</summary>
        Player1Won,

        /// <summary>2P の勝ち。</summary>
        Player2Won,

        /// <summary>引き分け (両方の駒の体力が同時に 0、または打ち切りで最低値が同じ)。</summary>
        Draw,
    }
}
