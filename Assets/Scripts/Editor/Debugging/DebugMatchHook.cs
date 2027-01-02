using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Presentation.Match;
using UnityEditor;

namespace Chess.Editor.Debugging
{
    /// <summary>
    /// デバッグの設定 (<see cref="DebugMatchSettings"/>) を、試合を作るときに読まれるよう <see cref="MatchSession"/> につなぐ (#146、docs/decisions/0039)
    /// エディタの読み込みのたび (起動、スクリプトの再読み込み、Play に入るときのドメインの再読み込み) につなぐので、ウィンドウを開いていなくても設定が使われる
    /// </summary>
    [InitializeOnLoad]
    internal static class DebugMatchHook
    {
        /// <summary>エディタの読み込みのたびに、試合の始めの指定を返す処理をつなぐ</summary>
        static DebugMatchHook()
        {
            MatchSession.DebugOpeningProvider = CreateOpening;
        }

        /// <summary>
        /// Play 中だけ、設定の指定を返す 編集中のサンプルの表示 (撮影のプレビュー、docs/decisions/0013) も試合を作るが、
        /// 撮影の見た目が各自の設定で変わらないよう、そのときは null (通常どおり) を返す
        /// </summary>
        /// <returns>試合の始めの指定 なければ null</returns>
        private static MatchOpening<Card> CreateOpening()
        {
            if (!EditorApplication.isPlaying) return null;
            return DebugMatchSettings.instance.CreateOpening();
        }
    }
}
