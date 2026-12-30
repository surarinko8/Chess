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

        /// <summary>ドローのコストが 1 枚ごとに + (霧の帳・霧の退き) 不利な効果 重ねがけできる (#135 で変更、docs/decisions/0037)</summary>
        DrawCostIncrease,

        /// <summary>通常の移動のコストが 1 マスにつき決まった値 (ナイトは 1 回につき決まった値) になる (鉛の足枷) 不利な効果 重ならない 量は 1 マスあたりのコスト</summary>
        LeadShackle,
    }
}
