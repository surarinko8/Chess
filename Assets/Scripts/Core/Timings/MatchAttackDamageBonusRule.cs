using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「この試合のあいだ、自分の攻撃カードのダメージ +」(王の賭け、#136) を働かせる処理 (docs/decisions/0025、0030)
    /// 欄は使った人の <see cref="LastingEffects.MatchAttackDamageBonus"/> 試合の終わりまで残るので戻さない (清めの香炉でも消えない有利な効果)
    /// </summary>
    internal sealed class MatchAttackDamageBonusRule : TimingRule
    {
        /// <summary>攻撃カードのダメージなら、与える人の欄の分だけ足す</summary>
        /// <param name="args">ダメージ</param>
        public override void OnDealDamage(DamageArgs args)
        {
            // 足し方は「次の攻撃 +2」(AttackDamageBonusRule) と同じ決まりにする (ユーザーの判断、#136)
            // 移動補助カードのダメージには足さず (docs/decisions/0028)、自分にも当たる攻撃の自分の分と、元のダメージが 0 の攻撃 (#120) にも足す
            // 大弩の巻き上げの +2 とは足し合わせ、朝霧の -1 などとは足し引きしてから最後に 0 で切る (docs/decisions/0025 の 2-A)
            if (args.Card != null && args.Card.Kind == CardKind.Attack)
            {
                args.Amount += args.Source.LastingEffects.MatchAttackDamageBonus;
            }
        }
    }
}
