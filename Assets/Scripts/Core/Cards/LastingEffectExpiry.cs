namespace Chess.Core.Cards
{
    /// <summary>
    /// しばらく続く効果が消えるとき (#110、docs/decisions/0030)
    /// 「この手番」「次の手番」は見る時点で変わるので、効果を持つプレイヤー (持ち主) のどの手番の区切りで消えるかで表す
    /// 画面は、今が持ち主の手番かどうかと合わせて「この手番の終わりまで」などの言葉にする
    /// </summary>
    public enum LastingEffectExpiry
    {
        /// <summary>
        /// 持ち主の手番の終わりに消える 今が持ち主の手番ならこの手番の終わり、相手の手番なら持ち主の次の手番の終わり
        /// 大弩の巻き上げ (攻撃カードを使っても消える)、霧の帳・鉛の足枷 (相手が使った手番に書かれ、持ち主の次の手番のあいだ働く) など
        /// </summary>
        OwnTurnEnd,

        /// <summary>持ち主の次の手番の終わりに消える (鍛冶場の蹄鉄を使った手番) 持ち主の手番を 1 回終えると <see cref="OwnTurnEnd"/> になる</summary>
        OwnNextTurnEnd,

        /// <summary>持ち主の相手の手番の終わりに消える (祝福の鐘の「次の相手の手番の終わりまで」)</summary>
        OpponentTurnEnd,

        /// <summary>持ち主の次の手番の始めに働いて消える (宝物庫の扉)</summary>
        OwnTurnStart,

        /// <summary>持ち主か相手かに関係なく、今の手番の終わりに消える (くくり罠の「その手番」、#134)</summary>
        CurrentTurnEnd,

        /// <summary>
        /// まだ効いておらず、持ち主の次の手番の始めに効き始め、その手番の終わりに消える (落とし穴・毒の薔薇の「罠に止まった人のその次の手番」、#134)
        /// 効き始めたあとは <see cref="OwnTurnEnd"/> になる
        /// </summary>
        OwnNextTurn,

        /// <summary>持ち主の次の次の手番の始めに働いて消える (薬草の干し場の 2 回目、#137) 持ち主の次の手番の始めを迎えると <see cref="OwnTurnStart"/> になる</summary>
        OwnSecondTurnStart,

        /// <summary>試合の終わりまで消えない (王の賭けの「この試合のあいだ」、#136)</summary>
        MatchEnd,
    }
}
