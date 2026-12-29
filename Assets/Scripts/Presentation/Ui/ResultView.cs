using System;
using Chess.Presentation.Layout;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chess.Presentation.Ui
{
    /// <summary>
    /// 試合の結果 (勝敗、理由、体力の最低値) と「もう一度」と「駒を選び直す」のボタンを出す (Issue #82)
    /// docs/decisions/0023 により、MatchSession が操作の結果を反映するときに <see cref="Show"/> を呼ぶ。
    /// <para>
    /// docs/decisions/0013、0017 により、Canvas・文字・ボタンは Prefab (Assets/Prefabs/Ui/ResultUi.prefab) に置いておき、
    /// ここでは文字の差し替えと Canvas の表示・非表示だけを行う。Canvas はコードで組み立てない。
    /// 毎フレームの処理 (Update) は持たない (docs/decisions/0012)。文字列の組み立ては <see cref="ResultState"/> が行う。
    /// 見た目と文言は仮 (#99 で決める)。
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ResultView : MonoBehaviour
    {
        /// <summary>結果の Canvas (Screen Space - Camera)。試合の間は無効にしておき、結果を出すときだけ有効にする。</summary>
        [SerializeField]
        private Canvas canvas;

        /// <summary>見出しの文字 (「1P の勝ち」など)。</summary>
        [SerializeField]
        private TMP_Text titleText;

        /// <summary>理由の文字。</summary>
        [SerializeField]
        private TMP_Text reasonText;

        /// <summary>比べた体力の最低値の文字。体力 0 での決着では空。</summary>
        [SerializeField]
        private TMP_Text detailText;

        /// <summary>「もう一度」ボタン。</summary>
        [SerializeField]
        private Button retryButton;

        /// <summary>「駒を選び直す」ボタン (Issue #83) 駒の選択のシーンへ戻る</summary>
        [SerializeField]
        private Button reselectButton;

        /// <summary>「もう一度」が押されたときに呼ばれる。始め直しは試合の持ち主 (MatchSession) が行う。</summary>
        public event Action RetryRequested;

        /// <summary>「駒を選び直す」が押されたときに呼ばれる シーンを移る処理は試合の持ち主 (MatchSession) が行う</summary>
        public event Action ReselectRequested;

        /// <summary>結果を表示しているか。</summary>
        public bool IsShown => canvas != null && canvas.enabled;

        /// <summary>有効になったときに、ボタンを結ぶ。</summary>
        private void OnEnable()
        {
            if (retryButton != null) retryButton.onClick.AddListener(OnRetryClicked);
            if (reselectButton != null) reselectButton.onClick.AddListener(OnReselectClicked);
        }

        /// <summary>無効になったときに、ボタンを外す。</summary>
        private void OnDisable()
        {
            if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
            if (reselectButton != null) reselectButton.onClick.RemoveListener(OnReselectClicked);
        }

        /// <summary>「もう一度」が押されたことを知らせる。</summary>
        private void OnRetryClicked()
        {
            RetryRequested?.Invoke();
        }

        /// <summary>「駒を選び直す」が押されたことを知らせる</summary>
        private void OnReselectClicked()
        {
            ReselectRequested?.Invoke();
        }

        /// <summary>結果を表示する。</summary>
        /// <param name="state">表示する値。</param>
        public void Show(ResultState state)
        {
            SetText(titleText, state.TitleText());
            SetText(reasonText, state.ReasonText());
            SetText(detailText, state.DetailText());
            if (canvas != null) canvas.enabled = true;
        }

        /// <summary>表示を消し、文字も空に戻す (シーンに保存される状態と同じにするため)。部品が未設定でも例外にしない。</summary>
        public void Hide()
        {
            if (canvas != null) canvas.enabled = false;
            SetText(titleText, string.Empty);
            SetText(reasonText, string.Empty);
            SetText(detailText, string.Empty);
        }

        /// <summary>文字を設定する。部品が未設定なら何もしない。</summary>
        /// <param name="target">文字の部品。</param>
        /// <param name="value">設定する文字列。</param>
        private static void SetText(TMP_Text target, string value)
        {
            if (target != null) target.text = value;
        }
    }
}
