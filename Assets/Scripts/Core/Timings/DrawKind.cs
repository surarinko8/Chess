namespace Chess.Core.Timings
{
    /// <summary>
    /// ドローの種類 ドロー時の処理が見分けるために使う (docs/decisions/0025)
    /// ドローのコストを変える処理 (霧の帳など) は通常のドローにだけ効く 最初の手札を配るときはドロー時を呼ばない
    /// </summary>
    public enum DrawKind
    {
        /// <summary>手番の中でコストを払って引く通常のドロー</summary>
        Normal,

        /// <summary>カードの効果で引く コストを払わず、手番のドローの回数にも数えない (#107 で決定)</summary>
        Effect,
    }
}
