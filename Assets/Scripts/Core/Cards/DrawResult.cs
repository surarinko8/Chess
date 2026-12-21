namespace Chess.Core.Cards
{
    /// <summary>ドローの結果。成功以外では山札・手札・コストは変わらない。</summary>
    public enum DrawResult
    {
        /// <summary>引けた。</summary>
        Success,

        /// <summary>手札が上限のため引けない (Q-09)。コストも払わない。</summary>
        HandFull,

        /// <summary>山札にも捨て札にも引けるカードがない。</summary>
        NoCards,

        /// <summary>コストが足りない。</summary>
        NotEnoughCost,
    }
}
