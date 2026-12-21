namespace Chess.Presentation.Layout
{
    /// <summary>
    /// <see cref="PlacementController.SelectSquare"/> の結果。表示の側が、何を見せるかを決めるのに使う (Issue #54)。
    /// </summary>
    public enum PlacementResult
    {
        /// <summary>何も起きなかった (初期配置が終わっているとき)。</summary>
        Ignored,

        /// <summary>駒を置いた。まだ置く駒が残っているので、次の人の置けるマスを見せる。</summary>
        Placed,

        /// <summary>最後の駒を置いて、初期配置が終わった。</summary>
        Completed,

        /// <summary>置けなかった (手前の列の外、盤の外、駒がいるマス)。盤は変わらない。</summary>
        Rejected
    }
}
