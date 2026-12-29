namespace Chess.Core.Timings
{
    /// <summary>
    /// 移動の種類 移動のタイミング (移動開始時・移動中・移動終了時) の処理が見分けるために使う (docs/decisions/0025)
    /// 移動開始時のコストの変更が効くのは通常の移動だけ 鉛の足枷は「移動補助カードの移動には効かない」(仕様書「カード一覧」)
    /// </summary>
    public enum MoveKind
    {
        /// <summary>コストを払って駒の規則で動く通常の移動</summary>
        Normal,

        /// <summary>カードの効果による移動 (移動補助カード、相手の駒を動かすカード、#109) 移動のコストは払わない</summary>
        Card,
    }
}
