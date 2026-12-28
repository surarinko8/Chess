using System;
using Chess.Core.Config;
using Chess.Core.Pieces;

namespace Chess.Core.Board
{
    /// <summary>
    /// プレイヤーごとの盤上の向きを1か所で表す (仕様「盤と配置」: 両者は向かい合い、前方は相手のいる向き)。
    /// Player1 は手前の列が Y = 0 で前方が Up、Player2 は手前の列が Y = 盤の高さ - 1 で前方が Down。
    /// 表示 (#24) と、攻撃範囲の「前方」(#22) も、この取り決めを使う。
    /// </summary>
    public static class PlayerSideExtensions
    {
        /// <summary>プレイヤーの手前の列 (初期配置で駒を置ける横1列) の Y 座標を返す。</summary>
        /// <param name="side">プレイヤー。</param>
        /// <param name="config">盤の高さを持つ設定。</param>
        /// <exception cref="ArgumentNullException"><paramref name="config"/> が null のとき。</exception>
        public static int GetHomeRow(this PlayerSide side, GameConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            return side.GetHomeRow(config.BoardHeight);
        }

        /// <summary>プレイヤーの手前の列の Y 座標を、盤の高さから返す。GameBoard が設定を持たないために用意している。</summary>
        /// <param name="side">プレイヤー。</param>
        /// <param name="boardHeight">盤の高さ (マス数)。</param>
        public static int GetHomeRow(this PlayerSide side, int boardHeight)
        {
            return side == PlayerSide.Player1 ? 0 : boardHeight - 1;
        }

        /// <summary>プレイヤーの前方 (相手のいる向き) を返す。</summary>
        /// <param name="side">プレイヤー。</param>
        public static Direction GetForward(this PlayerSide side)
        {
            return side == PlayerSide.Player1 ? Direction.Up : Direction.Down;
        }

        /// <summary>相手のプレイヤーを返す 手番の順番 (TurnOrder) とカードの場面 (Match.TryUseCard) が共用する</summary>
        /// <param name="side">プレイヤー</param>
        /// <returns>もう一方のプレイヤー</returns>
        public static PlayerSide Opponent(this PlayerSide side)
        {
            return side == PlayerSide.Player1 ? PlayerSide.Player2 : PlayerSide.Player1;
        }
    }
}
