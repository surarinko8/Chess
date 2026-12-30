using System;
using Chess.Core.Cards;
using Chess.Core.Pieces;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 続く効果「通常の移動にかかるコストが 1 マスにつき 2 (ナイトは 1 回につき 3) になる」(鉛の足枷、不利な効果、#110) を働かせ、期限で戻す処理 (docs/decisions/0025、0030)
    /// 欄は動く駒の持ち主の <see cref="LastingEffects.LeadShackleCostPerSquare"/> 相手が使った手番に書かれ、持ち主の次の手番が終わると 0 に戻す
    /// <para>
    /// コストを足すのではなく置き換えるので、既定の処理の一覧ではコストを足し引きする処理より前に並べる (docs/decisions/0025 の 2-A)
    /// </para>
    /// </summary>
    internal sealed class LeadShackleRule : TimingRule
    {
        /// <summary>
        /// 鉛の足枷がかかったナイトの、通常の移動 1 回あたりのコスト (仕様書「カード一覧」の queen-lead-shackle、ユーザーの判断、#110)
        /// ナイトは「1 マスにつき」ではなく「1 回につき」でコストを払う駒なので、マスの数では数えずにこの値にする
        /// </summary>
        internal const int KnightCostPerMove = 3;

        /// <summary>
        /// 通常の移動なら、進んだマスの数 × 1 マスあたりのコスト (ナイトは 1 回あたりのコスト) に置き換える 移動補助カードの移動には効かない
        /// </summary>
        /// <param name="args">移動</param>
        public override void OnMoveStart(MoveStartArgs args)
        {
            var costPerSquare = args.Mover.LastingEffects.LeadShackleCostPerSquare;
            if (args.Kind != MoveKind.Normal || costPerSquare == 0)
            {
                return;
            }
            if (args.Piece.Kind == PieceKind.Knight)
            {
                args.Cost = KnightCostPerMove;
                return;
            }
            // 進んだマスの数は縦・横・斜めのどれでも、縦と横の差の大きいほう
            // ポーンが一番手前の行から前に 2 マス進むとき (元のコストは 1) も 2 マスぶんと数える (Q-14、ユーザーの判断、#110)
            var squares = Math.Max(Math.Abs(args.Destination.X - args.From.X), Math.Abs(args.Destination.Y - args.From.Y));
            args.Cost = squares * costPerSquare;
        }

        /// <summary>手番を終える人の鉛の足枷を外す (「相手の次の手番」の期限)</summary>
        /// <param name="args">手番を終えるプレイヤー</param>
        public override void OnTurnEnd(TurnTimingArgs args)
        {
            args.Player.LastingEffects.Clear(LastingEffectKind.LeadShackle);
        }
    }
}
