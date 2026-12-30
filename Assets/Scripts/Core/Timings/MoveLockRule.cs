using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「その手番、その駒はそれ以上移動できない」(くくり罠、不利な効果、#134) を働かせ、期限で戻す処理 (docs/decisions/0025、0030)
    /// 欄は止まった駒の持ち主の <see cref="LastingEffects.MoveLock"/> 罠が発動したときにすぐ効き、今の手番の終わりに 0 に戻す
    /// </summary>
    internal sealed class MoveLockRule : TimingRule
    {
        /// <summary>
        /// 欄がかかった人が自分の駒を動かそうとしたら断る 通常の移動と移動補助カードの移動の両方を止める
        /// 相手の女王の扇で動かされるとき (動かす人と駒の持ち主が違う) は止めない (ユーザーの判断、#134)
        /// </summary>
        /// <param name="args">移動</param>
        public override void OnMoveStart(MoveStartArgs args)
        {
            if (args.Mover.LastingEffects.MoveLock > 0 && ReferenceEquals(args.Actor, args.Mover))
            {
                args.Cancel();
            }
        }

        /// <summary>
        /// 手番が終わったら両者の欄を戻す 「その手番」は罠が発動した手番で、女王の扇で相手の手番に発動させたときは、止まった人の手番ではない
        /// </summary>
        /// <param name="args">手番を終えるプレイヤー</param>
        public override void OnTurnEnd(TurnTimingArgs args)
        {
            args.Player.LastingEffects.Clear(LastingEffectKind.MoveLock);
            args.Opponent.LastingEffects.Clear(LastingEffectKind.MoveLock);
        }
    }
}
