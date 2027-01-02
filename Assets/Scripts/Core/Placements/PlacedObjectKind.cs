namespace Chess.Core.Placements
{
    /// <summary>
    /// 盤のマスに置くものの種類 (仕様書「罠」、#134、docs/decisions/0033) 画面はこれで絵を選ぶ
    /// 建造物 (辻の祠など) は #138 でここに足す
    /// </summary>
    public enum PlacedObjectKind
    {
        /// <summary>くくり罠 (common-snare) 相手には見えない 止まった駒はその手番それ以上自分で動けない</summary>
        Snare,

        /// <summary>落とし穴 (knight-pitfall) 相手には見えない 3 ダメージと、止まった人のその次の手番は移動補助カードを使えない</summary>
        Pitfall,

        /// <summary>毒の薔薇 (queen-poison-rose) 相手には見えない 3 ダメージと、止まった人のその次の手番は通常の移動のコストが 1 マスにつき +1</summary>
        PoisonRose,

        /// <summary>撒き菱 (四方の鉄菱、common-caltrops) 相手から見える 2 ダメージ 発動しても消えず、相手の次の手番の終わりまで残る</summary>
        Caltrops,
    }
}
