namespace Chess.Core.Results
{
    /// <summary>試合が終わった理由。結果の画面 (#27) で、何で決着したかを見せるために持つ。</summary>
    public enum MatchEndReason
    {
        /// <summary>まだ終わっていない。</summary>
        None,

        /// <summary>どちらか (または両方) の駒の体力が 0 になった。</summary>
        PieceDefeated,

        /// <summary>打ち切りのターン数 (GameConfig.DrawTurnLimit) で決着せず、体力の最低値を比べた。</summary>
        TurnLimit,
    }
}
