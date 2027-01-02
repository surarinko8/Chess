#if UNITY_EDITOR
using System;
using Chess.Core.Cards;
using Chess.Core.Matches;

namespace Chess.Presentation.Match
{
    /// <summary>
    /// <see cref="MatchSession"/> のうち、エディタのデバッグのウィンドウ (Assets/Scripts/Editor/Debugging、#146) から呼ぶための口
    /// ファイルごと UNITY_EDITOR で囲むので、ビルドには入らない (docs/decisions/0039) ウィンドウの処理そのものは Editor の asmdef に置き、ここは最小限にする
    /// 毎フレームの処理は持たない 書き換えたあとの表示は、ウィンドウが <see cref="DebugRefresh"/> を呼んで直す
    /// </summary>
    public sealed partial class MatchSession
    {
        /// <summary>
        /// 試合の始めの手札と山札の上の並びを返す処理 エディタのデバッグの設定がエディタの読み込みのたびにつなぐ
        /// null か、処理が null を返せば通常どおりに始める 試合を作るたび (やり直しも含む) に呼ぶので、設定を変えると次の試合から使われる
        /// </summary>
        public static Func<MatchOpening<Card>> DebugOpeningProvider { get; set; }

        /// <summary>
        /// 有効な試合の持ち主 Play 中にウィンドウが Find 系を使わずに見つけるため、有効になったときに覚え、無効になったときに消す
        /// 盤のシーンを Play していないときは null
        /// </summary>
        public static MatchSession DebugActive { get; private set; }

        /// <summary>今の試合 初期配置の間と、試合を始める前は null ウィンドウが値を読み、<see cref="MatchDebug"/> で書き換えるのに使う</summary>
        public Match<Card> DebugMatch => match;

        /// <summary>初期配置の間か、試合があるか (初期配置からやり直せる状態か)</summary>
        public bool DebugCanRestart => board != null;

        /// <summary>
        /// 試合の途中 (初期配置の間も含む) でも、今の駒の組み合わせのまま初期配置から始め直す (結果の「もう一度」と同じ動き、#146 のユーザーの判断)
        /// 最初の手札などの指定は、始め直した試合でも <see cref="DebugOpeningProvider"/> から読んで使う まだ盤がない (Play の直後) ときは何もしない
        /// </summary>
        public void DebugRestart()
        {
            if (!DebugCanRestart) return;
            RestartPlacement();
        }

        /// <summary>
        /// ウィンドウが試合を書き換えたあとに、表示を今の試合に合わせる 試合がないときは何もしない
        /// 移動モードの行き先 (コストで変わる) やカードの選びが古い値のまま残らないよう、選びを解いてから HUD・手札・結果・ボタンを直す
        /// </summary>
        public void DebugRefresh()
        {
            if (match == null) return;
            if (controller != null) controller.Cancel();
            if (cardController != null) cardController.Cancel();
            if (confirmDialog != null) confirmDialog.Hide();
            if (messageView != null) messageView.Hide();
            RefreshHighlight();
            RefreshCamera();
            RefreshState();
        }

        /// <summary>指定があれば、作った試合をその最初の手札と山札の上の並びで始める (docs/decisions/0039)</summary>
        /// <param name="started">指定で始めたら true にする</param>
        partial void StartWithDebugOpening(ref bool started)
        {
            MatchOpening<Card> opening = DebugOpeningProvider != null ? DebugOpeningProvider() : null;
            if (opening == null || opening.IsEmpty) return;
            MatchDebug.Start(match, opening);
            started = true;
        }

        /// <summary>有効な試合の持ち主として覚える・消す ほかの持ち主を覚えているときは、そちらを消さない</summary>
        /// <param name="active">有効になったら true、無効になったら false</param>
        partial void SetDebugActive(bool active)
        {
            if (active) DebugActive = this;
            else if (DebugActive == this) DebugActive = null;
        }
    }
}
#endif
