using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「自分の駒が受けるダメージを 1 回ごとに -」(祝福の鐘、#110) を働かせ、期限で戻す処理 (docs/decisions/0025、0030)
    /// 欄はダメージを受ける駒の持ち主の <see cref="LastingEffects.DamageReduction"/> 使った手番から、次の相手の手番の終わりまで効く
    /// </summary>
    internal sealed class DamageReductionRule : TimingRule
    {
        /// <summary>受ける駒の持ち主の欄の分だけ、ダメージを引く 自分へのダメージ (狼煙台など) にも効く 0 より下は試合が最後に切る</summary>
        /// <param name="args">ダメージ</param>
        public override void OnTakeDamage(DamageArgs args)
        {
            args.Amount -= args.Target.LastingEffects.DamageReduction;
        }

        /// <summary>手番を終える人の相手の欄を戻す (「次の相手の手番の終わりまで」の期限)</summary>
        /// <param name="args">手番を終えるプレイヤー</param>
        public override void OnTurnEnd(TurnTimingArgs args)
        {
            // 使うのは自分の手番なので、そのあと最初に終わる相手の手番が「次の相手の手番」になる
            args.Opponent.LastingEffects.Clear(LastingEffectKind.DamageReduction);
        }
    }
}
