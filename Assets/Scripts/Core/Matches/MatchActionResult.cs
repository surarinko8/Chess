namespace Chess.Core.Matches
{
    /// <summary>
    /// 試合への操作 (移動・ドロー・カードの使用・手番の終了) の結果。成功以外では試合の状態は変わらない。
    /// 画面 (#26、#27) や CPU・オンラインが、断られた理由を見分けられるように 1 つの列挙型にまとめる (docs/decisions/0019)。
    /// </summary>
    public enum MatchActionResult
    {
        /// <summary>行えた。</summary>
        Success,

        /// <summary>操作した人の手番ではない。</summary>
        NotYourTurn,

        /// <summary>試合が終わっている。</summary>
        MatchOver,

        /// <summary>行き先がその駒の動ける範囲にない (盤の外・駒のいるマス・途中を駒に遮られたマスを含む、#89)。</summary>
        CannotMove,

        /// <summary>コストが足りない。</summary>
        NotEnoughCost,

        /// <summary>手札が上限のため引けない (Q-09)。</summary>
        HandFull,

        /// <summary>山札にも捨て札にも引けるカードがない。</summary>
        NoCards,

        /// <summary>使おうとしたカードが手札にない。</summary>
        NotInHand,

        /// <summary>この場面ではカードの効果を与えられない (Card.CanApply が false)。</summary>
        CannotApply,
    }
}
