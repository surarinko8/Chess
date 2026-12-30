using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chess.Presentation.Ui
{
    /// <summary>
    /// 画面の真ん中に問いかけの文と「はい」「いいえ」を出す確認 (Issue #26 の満タンの回復カードの確認)
    /// 文は呼び出し側が渡すので、ドローの確認 (#69) と、相手が範囲にいない攻撃の確認 (#70) でも同じ Prefab を使い回せる
    /// <para>
    /// docs/decisions/0013、0017 により、Canvas (Screen Space - Camera)・後ろを暗くする幕・文字・ボタンは Prefab (Assets/Prefabs/Ui/ConfirmUi.prefab) に置き、
    /// ここでは文字の差し替えと Canvas の表示・非表示だけを行う 毎フレームの処理 (Update) は持たない (docs/decisions/0012)
    /// 出している間は、画面全体を覆う幕がクリックを受け止めるので、後ろの盤や手札は操作できない
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ConfirmDialogView : MonoBehaviour
    {
        /// <summary>確認の Canvas (Screen Space - Camera) 出していないあいだは無効にしておく</summary>
        [SerializeField]
        private Canvas canvas;

        /// <summary>問いかけの文</summary>
        [SerializeField]
        private TMP_Text messageText;

        /// <summary>「はい」ボタン</summary>
        [SerializeField]
        private Button yesButton;

        /// <summary>「いいえ」ボタン</summary>
        [SerializeField]
        private Button noButton;

        /// <summary>答えを渡す先 出していないあいだは null</summary>
        private Action<bool> pending;

        /// <summary>確認を出しているか</summary>
        public bool IsShowing => canvas != null && canvas.enabled;

        /// <summary>有効になったときにボタンを結ぶ</summary>
        private void OnEnable()
        {
            if (yesButton != null) yesButton.onClick.AddListener(OnYes);
            if (noButton != null) noButton.onClick.AddListener(OnNo);
        }

        /// <summary>無効になったときにボタンを外す</summary>
        private void OnDisable()
        {
            if (yesButton != null) yesButton.onClick.RemoveListener(OnYes);
            if (noButton != null) noButton.onClick.RemoveListener(OnNo);
        }

        /// <summary>確認を出す 出していた確認は答えを渡さずに置き換える</summary>
        /// <param name="message">問いかけの文</param>
        /// <param name="onAnswered">答えを受け取る処理 「はい」なら true 確認を閉じてから呼ぶ</param>
        public void Show(string message, Action<bool> onAnswered)
        {
            pending = onAnswered;
            if (messageText != null) messageText.text = message;
            if (canvas != null) canvas.enabled = true;
        }

        /// <summary>確認を閉じる 答えは渡さない 文字も空に戻す (シーンに保存される状態と同じにするため)</summary>
        public void Hide()
        {
            pending = null;
            if (canvas != null) canvas.enabled = false;
            if (messageText != null) messageText.text = string.Empty;
        }

        /// <summary>「はい」が押されたとき</summary>
        private void OnYes()
        {
            Answer(true);
        }

        /// <summary>「いいえ」が押されたとき</summary>
        private void OnNo()
        {
            Answer(false);
        }

        /// <summary>確認を閉じてから答えを渡す 渡した先が続けて別の確認を出せるよう、閉じるのを先にする</summary>
        /// <param name="yes">「はい」なら true</param>
        private void Answer(bool yes)
        {
            Action<bool> callback = pending;
            Hide();
            callback?.Invoke(yes);
        }
    }
}
