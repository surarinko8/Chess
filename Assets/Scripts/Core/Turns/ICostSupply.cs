namespace Chess.Core.Turns
{
    /// <summary>
    /// 1ターンに補充されるコストの量の決め方。1ターンの量は未決定 (Q-03) のため、差し替えられる形にする。
    /// docs/decisions/0008 によりインターフェースにした。固定・ターンごとに増加などの実装を後から足せる。
    /// </summary>
    public interface ICostSupply
    {
        /// <summary>そのターンに補充するコストの量を返す。</summary>
        /// <param name="turn">ターン番号 (1 から始まる)。</param>
        /// <returns>0 以上の量。</returns>
        int AmountForTurn(int turn);
    }
}
