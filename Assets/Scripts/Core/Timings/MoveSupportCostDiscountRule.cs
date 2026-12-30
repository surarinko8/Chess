using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「移動補助カードのコスト -」(鍛冶場の蹄鉄、#110) を働かせ、期限で戻す処理 (docs/decisions/0025、0030)
    /// 欄は使う人の <see cref="LastingEffects.MoveSupportCostDiscount"/> 使った手番と、使った人の次の手番の終わりまで効く
    /// </summary>
    internal sealed class MoveSupportCostDiscountRule : TimingRule
    {
        /// <summary>移動補助カードなら、使う人の欄の分だけコストを引く 0 より下は試合が最後に切る</summary>
        /// <param name="args">使うカード</param>
        public override void OnCardUse(CardUseArgs args)
        {
            if (args.Card.Kind == CardKind.MoveSupport)
            {
                args.Cost -= args.Player.LastingEffects.MoveSupportCostDiscount;
            }
        }

        /// <summary>手番を終える人の値引きを 1 手番ぶん進める (使った手番の分は次の手番まで残り、次の手番の分はその終わりに消える)</summary>
        /// <param name="args">手番を終えるプレイヤー</param>
        public override void OnTurnEnd(TurnTimingArgs args)
        {
            args.Player.LastingEffects.AdvanceMoveSupportCostDiscount();
        }
    }
}
