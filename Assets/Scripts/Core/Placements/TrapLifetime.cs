namespace Chess.Core.Placements
{
    /// <summary>罠が盤に残る長さ (仕様書「罠」の「残る長さはカードごと」、#134) 「〜まで残る」は使ったときから数える</summary>
    public enum TrapLifetime
    {
        /// <summary>発動するまで残り、発動すると消える (くくり罠・落とし穴・毒の薔薇)</summary>
        UntilTriggered,

        /// <summary>置いた人の相手の次の手番の終わりまで残り、発動しても消えない (四方の鉄菱、ユーザーの判断、#134)</summary>
        UntilOpponentTurnEnd,
    }
}
