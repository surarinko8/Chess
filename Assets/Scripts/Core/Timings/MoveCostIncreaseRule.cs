using System;
using Chess.Core.Cards;
using Chess.Core.Pieces;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「通常の移動にかかるコストが 1 マスにつき +」(毒の薔薇、不利な効果、#134) を働かせ、期限で戻す処理 (docs/decisions/0025、0030)
    /// 欄は罠に止まった人の <see cref="LastingEffects.MoveCostIncreasePerSquare"/> その次の手番の始めに効き始め (<see cref="PendingLastingEffectRule"/>)、その手番の終わりに 0 に戻す
    /// <para>
    /// 足す処理なので、コストを置き換える鉛の足枷 (<see cref="LeadShackleRule"/>) より後ろに並べる (docs/decisions/0025 の 2-A、0030)
    /// 足枷と重なると、ポーンの一番手前の行からの 2 マスは 2 × 2 + 2 = 6、ナイトは 3 + 1 = 4 になる
    /// </para>
    /// </summary>
    internal sealed class MoveCostIncreaseRule : TimingRule
    {
        /// <summary>
        /// 通常の移動なら、進んだマスの数 × 欄の量を足す ナイトは「1 回につき」でコストを払う駒なので、マスの数によらず欄の量を足す (ユーザーの判断、#134)
        /// 移動補助カードの移動には効かない
        /// </summary>
        /// <param name="args">移動</param>
        public override void OnMoveStart(MoveStartArgs args)
        {
            var perSquare = args.Mover.LastingEffects.MoveCostIncreasePerSquare;
            if (args.Kind != MoveKind.Normal || perSquare == 0)
            {
                return;
            }
            if (args.Piece.Kind == PieceKind.Knight)
            {
                args.Cost += perSquare;
                return;
            }
            // 進んだマスの数は縦・横・斜めのどれでも、縦と横の差の大きいほう
            // ポーンが一番手前の行から前に 2 マス進むとき (元のコストは 1) も 2 マスぶんと数える (Q-14、1 + 2 = 3、ユーザーの判断、#110)
            var squares = Math.Max(Math.Abs(args.Destination.X - args.From.X), Math.Abs(args.Destination.Y - args.From.Y));
            args.Cost += squares * perSquare;
        }

        /// <summary>手番を終える人の、効いている分を戻す 罠に止まった手番の終わりなら、次の手番から効く分は残る</summary>
        /// <param name="args">手番を終えるプレイヤー</param>
        public override void OnTurnEnd(TurnTimingArgs args)
        {
            args.Player.LastingEffects.ExpireActive(LastingEffectKind.MoveCostIncrease);
        }
    }
}
