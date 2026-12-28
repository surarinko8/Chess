using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 駒の色の取り決め。先攻 (白) の人の駒が白、後攻の人の駒が黒 (docs/design/game-design.md の Q-06)。
    /// 1P か 2P かではなく先攻かどうかで決めるので、HUD の「白」「黒」の表示と駒の色がそろう (#104)。
    /// Unity の型を使わないので、Unity を起動せずにテストできる。
    /// </summary>
    public static class PieceColorRule
    {
        /// <summary>持ち主の駒が白かどうか。</summary>
        /// <param name="owner">駒の持ち主。</param>
        /// <param name="firstPlayer">先攻 (白) のプレイヤー。</param>
        /// <returns>先攻の人の駒なら true、後攻の人の駒なら false。</returns>
        public static bool IsWhite(PlayerSide owner, PlayerSide firstPlayer)
        {
            return owner == firstPlayer;
        }
    }
}
