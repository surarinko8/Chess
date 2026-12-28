namespace Chess.Presentation.Layout
{
    /// <summary>
    /// <see cref="MoveController.SelectSquare"/> の結果。表示の側が、何を見せるかを決めるのに使う。
    /// </summary>
    public enum SquareSelectionResult
    {
        /// <summary>何も起きなかった (移動モードでないときに、駒のいないマスや相手の駒を選んだ、試合の前後に選んだなど)。</summary>
        Ignored,

        /// <summary>移動モードに入った。移動できるマスを強調表示する。</summary>
        EnteredMoveMode,

        /// <summary>選んだマスへ駒を動かし、コストを払って、移動モードを抜けた。</summary>
        Moved,

        /// <summary>移動せずに移動モードを抜けた (同じ駒をもう一度選んだ、移動先でないマスを選んだ、選んだあとに状態が変わって試合が移動を断った)。</summary>
        Cancelled,

        /// <summary>コストが足りず、動けなかった (払える行き先が 1 つもない駒を選んだ、または払えない行き先を選んだ) 「コストが不足している」と見せる 移動モードが続くかは <see cref="MoveController.IsMoveMode"/> で見る</summary>
        InsufficientCost,

        /// <summary>駒の周りに行けるマスがなく、移動モードに入れなかった</summary>
        NoDestination
    }
}
