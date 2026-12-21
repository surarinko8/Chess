using System.Collections;
using TMPro;
using UnityEngine;

namespace Chess.Presentation.Ui
{
    /// <summary>
    /// 画面の下に短いメッセージ (「コストが不足していて、移動できません」など) を出す (Issue #25)。
    /// <para>
    /// docs/decisions/0013 により、Canvas と文字はPrefab (Assets/Prefabs/Ui/MessageUi.prefab, docs/decisions/0017) に置いておき、
    /// ここでは文字の差し替えと、Canvas の表示・非表示だけを行う。Canvas はコードで組み立てない。
    /// 非表示は GameObject ではなく Canvas のコンポーネントを止めて行う (GameObject の切り替えより軽く、Canvas の作り直しが起きない)。
    /// 時間で消すのはコルーチンで行い、表示していないあいだは毎フレームの処理をしない (Update を持たない)。
    /// </para>
    /// <para>
    /// UI は Screen Space - Camera の Canvas に TextMeshPro で出す (docs/architecture.md。スクリーンショットに写るため)。
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MessageView : MonoBehaviour
    {
        /// <summary>メッセージの Canvas (Screen Space - Camera)。シーンでは無効にしておき、出すときだけ有効にする。</summary>
        [SerializeField]
        private Canvas canvas;

        /// <summary>メッセージの文字。日本語を含むフォント (docs/decisions/0011) を設定しておく。</summary>
        [SerializeField]
        private TMP_Text text;

        /// <summary>時間で消すためのコルーチン。動いていなければ null。</summary>
        private Coroutine hideRoutine;

        /// <summary>メッセージを出す。<see cref="Hide"/> するまで消さない。今のメッセージは置き換える。</summary>
        /// <param name="message">出す文。</param>
        public void Show(string message)
        {
            StopHideTimer();
            if (text != null) text.text = message;
            if (canvas != null) canvas.enabled = true;
        }

        /// <summary>メッセージを出し、指定の秒数がたったら消す。今のメッセージは置き換える。</summary>
        /// <param name="message">出す文。</param>
        /// <param name="seconds">表示する秒数。0 以下なら <see cref="Hide"/> するまで消さない。</param>
        public void Show(string message, float seconds)
        {
            Show(message);
            // コルーチンは有効な (OnEnable が呼ばれた) コンポーネントでしか動かない。
            // 無効なとき (Play していないときの Editor のプレビューも含む) は時間では消さない
            if (seconds > 0f && isActiveAndEnabled)
            {
                hideRoutine = StartCoroutine(HideAfter(seconds));
            }
        }

        /// <summary>メッセージを消す。文字も空に戻す (シーンに保存される状態と同じにするため)。</summary>
        public void Hide()
        {
            StopHideTimer();
            // 部品が未設定でも例外にしない (シーンを作り直す前の古いシーンを開いたときに、Editor のプレビューが呼ぶため)
            if (canvas != null) canvas.enabled = false;
            if (text != null) text.text = string.Empty;
        }

        /// <summary>
        /// 指定の秒数がたったら消す。時間を止めている (timeScale 0) ときも数えるので、実時間で待つ。
        /// </summary>
        /// <param name="seconds">待つ秒数。</param>
        /// <returns>コルーチン。</returns>
        private IEnumerator HideAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            hideRoutine = null;
            Hide();
        }

        /// <summary>時間で消すコルーチンが動いていれば止める (前のメッセージのタイマーで、新しいメッセージを消さないため)。</summary>
        private void StopHideTimer()
        {
            if (hideRoutine == null) return;
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        /// <summary>
        /// 無効になったとき。コルーチンは Unity が止めるので、覚えている参照も捨てる (次の表示で止めようとしないため)。
        /// 表示中にこのコンポーネントだけが無効になると、時間で消す処理が止まってメッセージが出たまま残るので、Canvas も止めて消す。
        /// </summary>
        private void OnDisable()
        {
            hideRoutine = null;
            if (canvas != null) canvas.enabled = false;
        }
    }
}
