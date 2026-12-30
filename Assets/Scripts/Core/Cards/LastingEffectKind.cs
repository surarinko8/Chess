namespace Chess.Core.Cards
{
    /// <summary>
    /// しばらく続く効果の種類 (仕様書「カード一覧」、#110、docs/decisions/0030)
    /// 値はプレイヤーの状態の欄 (<see cref="LastingEffects"/>) に持ち、タイミングの処理 (Timings.TimingRule) が読んで働かせる (docs/decisions/0024 の 2-A、0025)
    /// 種類ごとに、不利な効果 (デバフ) か (<see cref="LastingEffects.IsDebuff"/>) と、重ねがけできるか (<see cref="LastingEffects.IsStackable"/>) が決まっている (ユーザーの判断、#110)
    /// 清めの香炉は、だれがかけたかに関係なく不利な種類をすべて消す だれにかけるかは部品 (<see cref="AddLastingEffect"/>) が決める
    /// </summary>
    public enum LastingEffectKind
    {
        /// <summary>この手番に次に使う攻撃カードのダメージ + (大弩の巻き上げ・騎士の挑戦状) 有利な効果 重ならない</summary>
        AttackDamageBonus,

        /// <summary>移動補助カードのコスト - (鍛冶場の蹄鉄) 有利な効果 重ならない</summary>
        MoveSupportCostDiscount,

        /// <summary>自分の駒が受けるダメージを 1 回ごとに - (祝福の鐘) 有利な効果 重ならない</summary>
        DamageReduction,

        /// <summary>次の自分の手番に使えるコスト + (宝物庫の扉) 有利な効果 重ねがけできる</summary>
        NextTurnCostBonus,

        /// <summary>ドローのコストが 1 枚ごとに + (霧の帳) 不利な効果 重ならない</summary>
        DrawCostIncrease,

        /// <summary>通常の移動のコストが 1 マスにつき決まった値 (ナイトは 1 回につき決まった値) になる (鉛の足枷) 不利な効果 重ならない 量は 1 マスあたりのコスト</summary>
        LeadShackle,

        /// <summary>
        /// 自分で動かす移動 (通常の移動と移動補助カードの移動) ができない (くくり罠、#134) 不利な効果 重ねがけできる
        /// 相手の女王の扇で動かされるのは止めない 今の手番の終わりに消える
        /// </summary>
        MoveLock,

        /// <summary>移動補助カードを使えない (落とし穴、#134) 不利な効果 重ねがけできる 罠に止まった人のその次の手番に効く</summary>
        MoveSupportBan,

        /// <summary>
        /// 通常の移動のコストが 1 マスにつき + (ナイトは 1 回につき +) (毒の薔薇、#134) 不利な効果 重ねがけできる 量は 1 マスあたりに足すコスト
        /// 罠に止まった人のその次の手番に効く
        /// </summary>
        MoveCostIncrease,

        /// <summary>相手の攻撃カードのダメージを 1 回ごとに - (朝霧、#137) 不利な効果 重ねがけできる 相手の手番に使う人が書き、持ち主 (ダメージを与える側) の手番が終わると消える</summary>
        AttackDamageReduction,

        /// <summary>次と、その次の自分の手番の始めに回復 (薬草の干し場、#137) 有利な効果 重ねがけできる 量は 1 回あたりの回復量</summary>
        HealAtTurnStart,

        /// <summary>
        /// 次の自分の手番に使えるコスト - (借り物の時間の自分の分、王の関所の相手の分、#136) 不利な効果 重ねがけできる
        /// 借り物の時間は自分にかける不利な効果になる (清めの香炉で消える、docs/decisions/0030)
        /// </summary>
        NextTurnCostPenalty,

        /// <summary>次の自分の手番の始めにカードを引く (狼煙、#136) 有利な効果 重ねがけできる 量は引く枚数</summary>
        NextTurnDraw,

        /// <summary>
        /// この試合のあいだ、自分の攻撃カードのダメージ + (王の賭け、#136) 有利な効果 重ねがけできる (王の賭けは 1 試合に 1 枚だけなので、今は重ならない)
        /// 試合の終わりまで消えない 足し方は「次の攻撃 +」(<see cref="AttackDamageBonus"/>) と同じ決まり (ユーザーの判断、#136)
        /// </summary>
        MatchAttackDamageBonus,
    }
}
