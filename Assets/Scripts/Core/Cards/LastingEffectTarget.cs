namespace Chess.Core.Cards
{
    /// <summary>
    /// しばらく続く効果をだれにかけるか (#110、docs/decisions/0030) 部品 (<see cref="AddLastingEffect"/>) が持つ
    /// 不利な効果か (<see cref="LastingEffects.IsDebuff"/>) とは別で、自分に不利な効果をかけるカードも作れる
    /// </summary>
    public enum LastingEffectTarget
    {
        /// <summary>カードを使った人 (大弩の巻き上げ・鍛冶場の蹄鉄・祝福の鐘・宝物庫の扉)</summary>
        User,

        /// <summary>相手 (霧の帳・鉛の足枷)</summary>
        Opponent,
    }
}
