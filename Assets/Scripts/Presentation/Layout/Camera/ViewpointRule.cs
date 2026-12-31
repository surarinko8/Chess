using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// どの人のカメラで映すかの決め方 (Issue #145、docs/decisions/0038)。
    /// 開発用の交互操作 (1 つの画面で 1P と 2P が交代しながら操作する、Issue #14) のとき、操作する人 (手番の人、初期配置では置く人) のカメラに切り替える。
    /// 交互操作でなければ、いつも 1P の視点のままにする。
    /// </summary>
    public static class ViewpointRule
    {
        /// <summary>
        /// 交互操作モードが効くか。設定のチェックボックスがオンで、かつエディタか開発用ビルドのときだけ効く。
        /// 製品のビルドでは設定に関係なく無効にして、開発用の機能が出ないようにするため。
        /// </summary>
        /// <param name="setting">対戦の設定の「交互操作モード (開発用)」。</param>
        /// <param name="isEditorOrDevelopmentBuild">エディタか開発用ビルドか。</param>
        /// <returns>交互操作でカメラを切り替えるなら true。</returns>
        public static bool IsAlternating(bool setting, bool isEditorOrDevelopmentBuild)
        {
            return setting && isEditorOrDevelopmentBuild;
        }

        /// <summary>映すべき人 (どちらのカメラを使うか) を返す。</summary>
        /// <param name="alternating"><see cref="IsAlternating"/> の結果。</param>
        /// <param name="activePlayer">操作する人 (手番の人、初期配置では置く人)。</param>
        /// <returns>交互操作なら操作する人、そうでなければ 1P。</returns>
        public static PlayerSide ViewerFor(bool alternating, PlayerSide activePlayer)
        {
            return alternating ? activePlayer : PlayerSide.Player1;
        }
    }
}
