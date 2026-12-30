using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「この手番に次に使う攻撃カードのダメージ +」(大弩の巻き上げ・騎士の挑戦状、#110) を働かせ、期限で戻す処理 (docs/decisions/0025、0030)
    /// 欄は使った人の <see cref="LastingEffects.AttackDamageBonus"/> 攻撃カードを 1 回使うか、使った人の手番が終わると 0 に戻す
    /// </summary>
    internal sealed class AttackDamageBonusRule : TimingRule
    {
        /// <summary>攻撃カードのダメージなら、与える人の欄の分だけ足す</summary>
        /// <param name="args">ダメージ</param>
        public override void OnDealDamage(DamageArgs args)
        {
            // 攻城塔・陽動の蹄のダメージは移動補助カードのものなので足さない (docs/decisions/0028) カードの種類で見分ける
            // 範囲に入った駒にはすべて同じダメージを与える決まり (仕様書「カードの種類」) なので、自分にも当たる攻撃の自分へのダメージにも足す
            if (args.Card != null && args.Card.Kind == CardKind.Attack)
            {
                args.Amount += args.Source.LastingEffects.AttackDamageBonus;
            }
        }

        /// <summary>攻撃カードを使い終えたら欄を戻す 相手に当たらなかったときも「次に使う攻撃カード」を使ったので戻す</summary>
        /// <param name="args">使ったカード</param>
        public override void OnCardEffectEnd(CardEffectEndArgs args)
        {
            if (args.Card.Kind == CardKind.Attack)
            {
                args.Player.LastingEffects.Clear(LastingEffectKind.AttackDamageBonus);
            }
        }

        /// <summary>手番を終える人の欄を戻す (「この手番に」の期限)</summary>
        /// <param name="args">手番を終えるプレイヤー</param>
        public override void OnTurnEnd(TurnTimingArgs args)
        {
            args.Player.LastingEffects.Clear(LastingEffectKind.AttackDamageBonus);
        }
    }
}
