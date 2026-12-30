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

        /// <summary>行き先がその駒の動ける範囲にない (盤の外・駒のいるマス・途中を駒に遮られたマスを含む、#89)。移動開始時の処理が移動を断ったときも、これになる (docs/decisions/0025)</summary>
        CannotMove,

        /// <summary>コストが足りない。</summary>
        NotEnoughCost,

        /// <summary>手札が上限のため引けない (Q-09)。</summary>
        HandFull,

        /// <summary>山札にも捨て札にも引けるカードがない。</summary>
        NoCards,

        /// <summary>使おうとしたカードが手札にない。</summary>
        NotInHand,

        /// <summary>この場面ではカードの効果を与えられない (Card.CanApply が false)。カード使用時の処理が使用を断ったときも、これになる (docs/decisions/0025)</summary>
        CannotApply,

        /// <summary>
        /// 続きの移動 (千鳥足の行軍の 2 回目) を選ぶ途中なので、ほかの操作はできない (ユーザーの判断、docs/decisions/0028)
        /// 2 回目の行き先を選ぶ (Match.TryFollowUpMove) か、止める (Match.StopFollowUpMove) と、ほかの操作ができるようになる
        /// </summary>
        FollowUpMovePending,

        /// <summary>続きの移動を選ぶ途中ではないので、2 回目の行き先を選ぶ操作も止める操作もできない</summary>
        NoFollowUpMove,

        /// <summary>
        /// 使ったカードの選ぶ段階 (古い地図・拾い物、#136) の途中なので、ほかの操作はできない (ユーザーの判断、docs/decisions/0036)
        /// 手札に加えるカードを選ぶ (Match.TryChooseCard) と、ほかの操作ができるようになる
        /// </summary>
        CardChoicePending,

        /// <summary>選ぶ段階の途中ではないので、カードを選ぶ操作はできない</summary>
        NoCardChoice,
    }
}
