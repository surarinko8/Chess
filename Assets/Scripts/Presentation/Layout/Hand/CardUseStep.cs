namespace Chess.Presentation.Layout
{
    /// <summary>手札のカードを選ぶ・使う操作 (<see cref="CardUseController"/>) で何が起きたか (Issue #26) 画面はこれを見て表示を直す</summary>
    public enum CardUseStep
    {
        /// <summary>何も変わらなかった (選べない添え字、選んでいないときの使用、確認の途中の別の操作など)</summary>
        Ignored,

        /// <summary>カードを選んだ (か、選んだままになった)</summary>
        Selected,

        /// <summary>選びを解いた</summary>
        Cancelled,

        /// <summary>使う前の確認が要る (満タンの駒への回復カード) 「はい」か「いいえ」を待つ</summary>
        NeedsConfirmation,

        /// <summary>カードを使った (千鳥足の行軍の続きを選んだ・止めたときも含む) 手札・コスト・盤が変わった</summary>
        Used,

        /// <summary>行き先を選ぶカードを使おうとして、行き先を選ぶ段階に入った まだ使っていない 候補のマスと「戻る」を出し、視点を真上にする (docs/decisions/0035)</summary>
        ChoosingDestination,

        /// <summary>カードを使い、続きの移動 (千鳥足の行軍の 2 回目) を選ぶ途中になった 候補のマスと「ここで止める」を出す (docs/decisions/0028)</summary>
        FollowUpPending,

        /// <summary>使えなかった 理由は <see cref="CardUseController.LastRefusal"/></summary>
        Refused,
    }
}
