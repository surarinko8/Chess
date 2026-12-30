using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「次と、その次の自分の手番の始めに回復」(薬草の干し場、#137) を働かせる処理 (docs/decisions/0025、0030)
    /// 欄は手番を始める人の <see cref="LastingEffects"/> 手番の始めに取り出して回復し、次の次の分を次の分へ進める
    /// </summary>
    internal sealed class HealAtTurnStartRule : TimingRule
    {
        /// <summary>回復はタイミングを通すので、試合のタイミング</summary>
        private readonly EffectTimings _timings;

        /// <summary>回復を通す試合のタイミングを受け取って作る</summary>
        /// <param name="timings">試合のタイミング</param>
        public HealAtTurnStartRule(EffectTimings timings)
        {
            _timings = timings;
        }

        /// <summary>手番を始める人の欄の分だけ、自分の駒を回復する</summary>
        /// <param name="args">手番を始めるプレイヤー</param>
        public override void OnTurnStart(TurnTimingArgs args)
        {
            var amount = args.Player.LastingEffects.TakeHealAtTurnStart();
            if (amount > 0)
            {
                // カードによらない回復なので、もとになったカードは null 体力が実際に増えたときだけ回復の回数に数える (docs/decisions/0025)
                _timings.Heal(args.Player.Piece, amount, null);
            }
        }
    }
}
