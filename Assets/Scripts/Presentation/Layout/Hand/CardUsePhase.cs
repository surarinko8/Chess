namespace Chess.Presentation.Layout
{
    /// <summary>
    /// カードを使う操作の段階 (Issue #130、docs/decisions/0035) 「カードを使う」と「行き先 (や範囲) を選ぶ」は別の段階で、
    /// 選ぶ段階に入っても、決めるまではコストもカードも使わず、取り消せる
    /// 攻撃カードの範囲を選ぶ段階 (#70) も、ここに段階を足して同じ形で扱う
    /// </summary>
    public enum CardUsePhase
    {
        /// <summary>手札からカードを選んでいる (何も選んでいないときも含む)</summary>
        Selecting,

        /// <summary>行き先を選ぶ段階 光ったマスを選ぶと使い、取り消すと <see cref="Selecting"/> に戻る</summary>
        ChoosingDestination,
    }
}
