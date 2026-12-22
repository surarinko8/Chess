namespace Chess.Core.Cards
{
    /// <summary>手札のカードを使った結果。成功以外では手札・捨て札・コストは変わらない。</summary>
    public enum PlayResult
    {
        /// <summary>コストを払って使い、捨て札に置いた。</summary>
        Success,

        /// <summary>そのカードが手札にない。</summary>
        NotInHand,

        /// <summary>コストが足りない。</summary>
        NotEnoughCost,

        /// <summary>この場面では効果を与えられない (<see cref="Card.CanApply"/> が false)。<see cref="CardActions.TryUse"/> だけが返す。</summary>
        CannotApply,
    }
}
