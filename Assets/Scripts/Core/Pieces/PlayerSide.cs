namespace Chess.Core.Pieces
{
    /// <summary>
    /// どちらのプレイヤーか (1P / 2P)。駒の持ち主を表す (docs/decisions/0007)。
    /// 先攻後攻 (#8) とは別の概念で、試合を通して変わらない。どちらが先に動くかはここでは決めない。
    /// </summary>
    public enum PlayerSide
    {
        /// <summary>1P。</summary>
        Player1,

        /// <summary>2P。</summary>
        Player2,
    }
}
