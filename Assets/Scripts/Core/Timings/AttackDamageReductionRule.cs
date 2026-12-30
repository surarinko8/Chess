using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「自分の攻撃カードのダメージを 1 回ごとに -」(朝霧の、かけられた側の効果、不利な効果、#137) を働かせ、期限で戻す処理 (docs/decisions/0025、0030)
    /// 欄はダメージを与える人 (カードを使った人) の <see cref="LastingEffects.AttackDamageReduction"/> 相手が使った手番に書かれ、持ち主の次の手番が終わると 0 に戻す
    /// </summary>
    internal sealed class AttackDamageReductionRule : TimingRule
    {
        /// <summary>攻撃カードのダメージなら、与える人の欄の分だけ引く 0 より下は試合が最後に切る</summary>
        /// <param name="args">ダメージ</param>
        public override void OnDealDamage(DamageArgs args)
        {
            // 「攻撃カードのダメージ」なので、移動補助カード (攻城塔・陽動の蹄) や自分への特殊カードのダメージには効かない
            // 大弩の巻き上げの +2 と同じく、カードの種類で見分ける (docs/decisions/0028)
            if (args.Card != null && args.Card.Kind == CardKind.Attack)
            {
                args.Amount -= args.Source.LastingEffects.AttackDamageReduction;
            }
        }

        /// <summary>手番を終える人の欄を戻す (「相手の次の手番」の期限)</summary>
        /// <param name="args">手番を終えるプレイヤー</param>
        public override void OnTurnEnd(TurnTimingArgs args)
        {
            // 使うのは相手の手番なので、持ち主の手番が終わったときに戻す (使った人の手番の終わりでは戻らない)
            args.Player.LastingEffects.Clear(LastingEffectKind.AttackDamageReduction);
        }
    }
}
