namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 手札のカードを今使えるか (Issue #26) 画面は使えないカードを暗く出し、「使用する」を押せなくする
    /// 判定は Core (Match.CheckUseCard) に任せ、ここでは画面で見分けたい理由にまとめる
    /// </summary>
    public enum CardUsability
    {
        /// <summary>使える</summary>
        Usable,

        /// <summary>コストが足りない</summary>
        NotEnoughCost,

        /// <summary>この場面では効果を与えられない (1 回の手番に 1 枚だけのカードを使ったあとなど) カード使用時の処理が断ったときも含む</summary>
        CannotApply,

        /// <summary>行き先を選んで使う移動補助カード 行き先の選び方は別の Issue で作るので、この画面では使えない (#26 のユーザーの判断)</summary>
        NeedsDestination,

        /// <summary>試合の前後か、続きの移動 (千鳥足の行軍の 2 回目) を選ぶ途中で、どのカードも使えない</summary>
        Unavailable,
    }
}
