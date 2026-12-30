using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「移動補助カードを使えない」(落とし穴、不利な効果、#134) を働かせ、期限で戻す処理 (docs/decisions/0025、0030)
    /// 欄は罠に止まった人の <see cref="LastingEffects.MoveSupportBan"/> その次の手番の始めに効き始め (<see cref="PendingLastingEffectRule"/>)、その手番の終わりに 0 に戻す
    /// </summary>
    internal sealed class MoveSupportBanRule : TimingRule
    {
        /// <summary>欄がかかった人が移動補助カードを使おうとしたら断る</summary>
        /// <param name="args">使うカード</param>
        public override void OnCardUse(CardUseArgs args)
        {
            if (args.Card.Kind == CardKind.MoveSupport && args.Player.LastingEffects.MoveSupportBan > 0)
            {
                args.Cancel();
            }
        }

        /// <summary>手番を終える人の、効いている分を戻す 罠に止まった手番の終わりなら、次の手番から効く分は残る</summary>
        /// <param name="args">手番を終えるプレイヤー</param>
        public override void OnTurnEnd(TurnTimingArgs args)
        {
            args.Player.LastingEffects.ExpireActive(LastingEffectKind.MoveSupportBan);
        }
    }
}
