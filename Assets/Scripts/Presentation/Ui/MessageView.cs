using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chess.Presentation.Ui
{
    /// <summary>
    /// 画面の下に短いメッセージ (「コストが不足していて、移動できません」など) を数秒だけ出す (Issue #25)。
    /// <para>
    /// docs/architecture.md の取り決めどおり、UI は Screen Space - Camera の Canvas に TextMeshPro で出す (スクリーンショットに写るため)。
    /// Canvas と文字は、表示するときにここで生成して子に置く。シーンには保存しない (docs/decisions/0010 と同じ後片付けの約束)。
    /// 編集中に見せるための文字をシーンに保存してしまうと、保存のたびにシーンが変わってしまうため。
    /// </para>
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class MessageView : MonoBehaviour
    {
        /// <summary>Canvas を映すカメラ (Screen Space - Camera の描画先)。</summary>
        [SerializeField]
        private Camera uiCamera;

        /// <summary>文字のフォント。日本語の文字を含むものを設定する (docs/decisions/0011)。</summary>
        [SerializeField]
        private TMP_FontAsset font;

        /// <summary>Canvas をカメラから何 m 手前に置くか。盤や駒より手前にして、隠れないようにする。</summary>
        [SerializeField]
        [Min(0.1f)]
        private float planeDistance = 1f;

        /// <summary>今出すべきメッセージ。出していなければ null。</summary>
        private string message;

        /// <summary>メッセージが消えるまでの残り秒数。0 以下なら自動では消えない (編集中の確認用)。</summary>
        private float remainingSeconds;

        /// <summary>
        /// メッセージを出す。今のメッセージは置き換える。
        /// </summary>
        /// <param name="text">出す文。</param>
        /// <param name="seconds">表示する秒数。0 以下なら <see cref="Hide"/> するまで消さない。Play していないときは常に消さない。</param>
        public void Show(string text, float seconds)
        {
            message = text;
            remainingSeconds = Application.isPlaying ? seconds : 0f;
            if (isActiveAndEnabled) Rebuild();
        }

        /// <summary>メッセージを消す。</summary>
        public void Hide()
        {
            message = null;
            remainingSeconds = 0f;
            if (isActiveAndEnabled) Rebuild();
        }

        /// <summary>有効になったときに、今の状態から作り直す (BoardView と同じ流れ。docs/decisions/0010)。</summary>
        private void OnEnable()
        {
            Rebuild();
        }

        /// <summary>無効になったときに消す。非アクティブにしている最中は子を消せないので消さず、次の OnEnable で消す。</summary>
        private void OnDisable()
        {
            if (!gameObject.activeInHierarchy) return;
            GeneratedObjects.ClearChildren(transform);
        }

        /// <summary>破棄されるときにも消す。</summary>
        private void OnDestroy()
        {
            GeneratedObjects.ClearChildren(transform);
        }

        /// <summary>残り秒数を減らし、0 になったら消す。時間を止めている (timeScale 0) ときも数えるので、実時間を使う。</summary>
        private void Update()
        {
            if (message == null || remainingSeconds <= 0f) return;
            remainingSeconds -= Time.unscaledDeltaTime;
            if (remainingSeconds <= 0f) Hide();
        }

        /// <summary>今の Canvas を消し、メッセージがあれば作り直す。</summary>
        private void Rebuild()
        {
            GeneratedObjects.ClearChildren(transform);
            if (string.IsNullOrEmpty(message)) return;

            var canvasObject = new GameObject("Message Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.layer = LayerMask.NameToLayer("UI");

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = uiCamera != null ? uiCamera : Camera.main;
            canvas.planeDistance = planeDistance;

            // 画面の大きさが変わっても、文字の大きさが同じ割合になるようにする (基準は 1920x1080)
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // 盤の上でも読めるよう、暗い半透明の帯を文字の下に敷く
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(canvasObject.transform, false);
            background.layer = canvasObject.layer;
            var backgroundImage = background.GetComponent<Image>();
            backgroundImage.color = new Color(0f, 0f, 0f, 0.75f);
            // 画面のクリックを邪魔しない (盤のクリックは Physics Raycaster で受けているので、UI が奪わないようにする)
            backgroundImage.raycastTarget = false;
            var backgroundRect = (RectTransform)background.transform;
            backgroundRect.anchorMin = backgroundRect.anchorMax = new Vector2(0.5f, 0.12f);
            backgroundRect.pivot = new Vector2(0.5f, 0.5f);
            backgroundRect.sizeDelta = new Vector2(1000f, 120f);

            var textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(background.transform, false);
            textObject.layer = canvasObject.layer;
            var text = textObject.GetComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = message;
            text.fontSize = 48f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            var textRect = (RectTransform)textObject.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;

            GeneratedObjects.Mark(canvasObject);
        }
    }
}
