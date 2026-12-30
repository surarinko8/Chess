using System.Collections.Generic;
using Chess.Core.Placements;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 盤に置かれた罠を発動させ、期限で取り除く処理 (仕様書「罠」、#134、docs/decisions/0025、0033)
    /// 罠は相手の駒がそのマスに止まったときに発動するので、移動終了時に止まったマスだけを見る (通過・飛び越えでは発動しない)
    /// 通常の移動・移動補助カードの移動・女王の扇で動かされた移動のどれでも、止まれば発動する 入れ替えの仮面は移動ではないので発動しない (docs/decisions/0028)
    /// <para>
    /// 罠のダメージは、置いた人が与えるダメージとしてタイミングを通す (祝福の鐘の -1 は効く 罠は攻撃カードではないので、大弩の巻き上げの +2 は効かない)
    /// </para>
    /// </summary>
    internal sealed class TrapRule : TimingRule
    {
        /// <summary>ダメージをタイミングを通して与え、プレイヤーを引くための試合のタイミング</summary>
        private readonly EffectTimings _timings;

        /// <summary>発動する罠を集める作業用のバッファ 移動のたびに一覧を作らないよう使い回す (docs/decisions/0016 と同じ考え)</summary>
        private readonly List<PlacedObject> _triggered = new List<PlacedObject>();

        /// <summary>試合のタイミングを決めて作る 作るのは試合のタイミング (EffectTimings) だけ</summary>
        /// <param name="timings">試合のタイミング</param>
        internal TrapRule(EffectTimings timings)
        {
            _timings = timings;
        }

        /// <summary>止まったマスにある、止まった駒の持ち主の相手の罠を、置いた順に発動させる 自分の罠は発動しない</summary>
        /// <param name="args">止まったマス</param>
        public override void OnMoveEnd(MoveEndArgs args)
        {
            var placements = _timings.Placements;
            placements.CollectTriggered(args.Mover.Side, args.Destination, _triggered);
            for (var i = 0; i < _triggered.Count; i++)
            {
                var placed = _triggered[i];
                var trap = placed.Trap;
                // 発動して消える罠は先に取り除く ダメージで試合が終わっても、発動した罠を盤に残さないため
                if (trap.Lifetime == TrapLifetime.UntilTriggered)
                {
                    placements.Remove(placed);
                }
                if (trap.Damage > 0)
                {
                    _timings.DealDamage(_timings.GetPlayer(placed.Owner), args.Piece, trap.Damage, placed.Card);
                }
                if (trap.VictimEffect.HasValue)
                {
                    // 落とし穴・毒の薔薇は止まった人のその次の手番に効く くくり罠はすぐ効く (ユーザーの判断、#134)
                    if (trap.VictimEffectFromNextTurn)
                    {
                        args.Mover.LastingEffects.AddFromOwnNextTurn(trap.VictimEffect.Value, trap.VictimEffectAmount);
                    }
                    else
                    {
                        args.Mover.LastingEffects.Add(trap.VictimEffect.Value, trap.VictimEffectAmount);
                    }
                }
            }
            _triggered.Clear();
        }

        /// <summary>期限が来た罠 (置いた人の相手の手番が終わった四方の鉄菱) を取り除く</summary>
        /// <param name="args">手番を終えるプレイヤー</param>
        public override void OnTurnEnd(TurnTimingArgs args)
        {
            _timings.Placements.RemoveExpired(args.Player.Side);
        }
    }
}
