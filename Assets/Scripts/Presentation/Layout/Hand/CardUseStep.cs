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

        /// <summary>カードを使った 手札・コスト・盤が変わった</summary>
        Used,

        /// <summary>使えなかった 理由は <see cref="CardUseController.LastRefusal"/></summary>
        Refused,
    }
}
