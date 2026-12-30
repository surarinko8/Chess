using System;
using System.Collections.Generic;
using Chess.Core.Cards;
using Chess.Presentation.Layout;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Chess.Presentation.Ui
{
    /// <summary>
    /// 手番の人の手札を画面下に縮めて並べ、マウスを乗せたカードを上に飛び出させる表示 (Issue #26、#22 のコメント)
    /// カードのクリック・ドラッグアンドドロップ・「使用する」ボタンの操作を、試合の持ち主 (MatchSession) にイベントで知らせる
    /// 何を選んでいるか・使えるかの判断はしない (操作の状態は <see cref="CardUseController"/>、判定は Core)
    /// <para>
    /// docs/decisions/0013、0017 により、Canvas (Screen Space - Camera)・手札の帯・「使用する」ボタンは Prefab (Assets/Prefabs/Ui/HandUi.prefab) に置いておく
    /// カードは試合の始めに <see cref="Build"/> で手札の上限の枚数だけ Prefab (HandCard.prefab) から作り、表示・非表示と中身の差し替えだけで使い回す
    /// 毎フレームの処理 (Update) は持たず、並びを直すのは手札が変わったとき・マウスが乗り降りしたとき・ドラッグの通知が来たときだけ (docs/decisions/0012)
    /// 並べる位置の計算は <see cref="HandLayout"/> (Presentation/Layout) が行う
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HandView : MonoBehaviour
    {
        /// <summary>手札の Canvas (Screen Space - Camera) 試合がないあいだは無効にしておく</summary>
        [SerializeField]
        private Canvas canvas;

        /// <summary>
        /// 手札の帯 カードと「使用する」ボタンの親 画面下の真ん中に置き、基準点 (pivot) を下の辺の真ん中にしておく
        /// 帯の上の縁より上でカードを落とすと使う (#26 のユーザーの判断)
        /// </summary>
        [SerializeField]
        private RectTransform cardRoot;

        /// <summary>カード 1 枚の Prefab (Assets/Prefabs/Ui/HandCard.prefab)</summary>
        [SerializeField]
        private HandCardView cardPrefab;

        /// <summary>選んだカードの上に出す「使用する」ボタン</summary>
        [SerializeField]
        private Button useButton;

        /// <summary>
        /// 千鳥足の行軍の続きの移動を選ぶ間だけ出す「ここで止める」ボタン (Issue #130、docs/decisions/0028) 「使用する」ボタンと同じく帯の下に置き、
        /// 位置は選んだカードがないので手札の真ん中の上 null なら止めるボタンなしで動く
        /// </summary>
        [SerializeField]
        private Button stopButton;

        /// <summary>
        /// 行き先を選ぶ段階の間だけ出す「戻る」ボタン (Issue #130、docs/decisions/0035) 手札の段階に戻る 位置は「ここで止める」と同じ (同時には出ない)
        /// null なら戻るボタンなしで動く (右クリックでは戻れる)
        /// </summary>
        [SerializeField]
        private Button backButton;

        /// <summary>隣のカードの中心どうしの間隔 カードの幅より狭くして重ねる (縮めて並べる)</summary>
        [SerializeField]
        [Min(1f)]
        private float cardSpacing = 120f;

        /// <summary>手札を並べてよい幅</summary>
        [SerializeField]
        [Min(1f)]
        private float maxWidth = 900f;

        /// <summary>マウスを乗せたカードと選んだカードが上に飛び出す高さ</summary>
        [SerializeField]
        [Min(0f)]
        private float hoverRaise = 70f;

        /// <summary>飛び出していないカードの中心の、帯の下の縁からの高さ カードの下の側は画面の外に少しはみ出してよい</summary>
        [SerializeField]
        private float baseY = 90f;

        /// <summary>「使用する」ボタンを、選んだカードの上の縁からどれだけ上に出すか</summary>
        [SerializeField]
        private float useButtonGap = 40f;

        /// <summary>作ったカード 添え字は手札の添え字と同じ <see cref="Build"/> の前は空</summary>
        private HandCardView[] slots = Array.Empty<HandCardView>();

        /// <summary>並べ方の計算 インスペクターの値から、初めて使うときに作る</summary>
        private HandLayout layout;

        /// <summary>今出している手札の枚数</summary>
        private int shownCount;

        /// <summary>選んでいるカードの添え字 選んでいなければ -1</summary>
        private int selectedIndex = -1;

        /// <summary>マウスが乗っているカードの添え字 乗っていなければ -1</summary>
        private int hoveredIndex = -1;

        /// <summary>ドラッグしているカードの添え字 していなければ -1</summary>
        private int draggingIndex = -1;

        /// <summary>カードがクリックされた (左クリック) 引数は手札の添え字</summary>
        public event Action<int> CardClicked;

        /// <summary>選びを解く操作 (カードの右クリック) があった</summary>
        public event Action CancelRequested;

        /// <summary>カードのドラッグが始まった 引数は手札の添え字</summary>
        public event Action<int> DragStarted;

        /// <summary>ドラッグしたカードが落とされた 引数は手札の添え字と、使う位置 (帯より上) に落とされたか 落とした位置は行き先には使わない (docs/decisions/0035)</summary>
        public event Action<int, bool> DragEnded;

        /// <summary>「戻る」ボタンが押された</summary>
        public event Action BackRequested;

        /// <summary>「ここで止める」ボタンが押された</summary>
        public event Action StopRequested;

        /// <summary>「使用する」ボタンが押された</summary>
        public event Action UseRequested;

        /// <summary>有効になったときに「使用する」ボタンを結ぶ</summary>
        private void OnEnable()
        {
            if (useButton != null) useButton.onClick.AddListener(OnUseClicked);
            if (stopButton != null) stopButton.onClick.AddListener(OnStopClicked);
            if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
        }

        /// <summary>無効になったときに「使用する」ボタンを外す</summary>
        private void OnDisable()
        {
            if (useButton != null) useButton.onClick.RemoveListener(OnUseClicked);
            if (stopButton != null) stopButton.onClick.RemoveListener(OnStopClicked);
            if (backButton != null) backButton.onClick.RemoveListener(OnBackClicked);
        }

        /// <summary>
        /// カードを手札の上限の枚数だけ作り、非表示で置く 試合の始めに 1 回呼ぶ
        /// 同じ枚数で作ってあれば何もしない (撮影のプレビューの片付けで外から消されていたら作り直す)
        /// </summary>
        /// <param name="slotCount">作る枚数 (手札の上限) 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="slotCount"/> が 0 以下のとき</exception>
        public void Build(int slotCount)
        {
            if (slotCount <= 0) throw new ArgumentOutOfRangeException(nameof(slotCount), slotCount, "手札の上限は 1 以上");
            if (slots.Length == slotCount && AllSlotsAlive()) return;
            if (cardPrefab == null || cardRoot == null)
            {
                Debug.LogWarning($"カードの Prefab か手札の帯が {nameof(HandView)} に設定されていないため、手札を出しません。", this);
                return;
            }
            DestroySlots();
            slots = new HandCardView[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                HandCardView slot = Instantiate(cardPrefab, cardRoot);
                slot.name = $"HandCard {i}";
                slot.Bind(this, i);
                slot.gameObject.SetActive(false);
                slots[i] = slot;
            }
        }

        /// <summary>
        /// 手札を出す 手札が替わったとき・選びが変わったとき・使えるかが変わりうる操作のあと (操作の結果を反映するとき) にだけ呼ぶ
        /// 同じカードのままの枠は文字を書き直さない
        /// </summary>
        /// <param name="hand">手番の人の手札</param>
        /// <param name="usabilities">カードごとの使えるか 添え字は手札と同じ</param>
        /// <param name="selected">選んでいるカードの添え字 選んでいなければ -1</param>
        public void Show(IReadOnlyList<Card> hand, IReadOnlyList<CardUsability> usabilities, int selected)
        {
            if (canvas != null) canvas.enabled = true;
            // 手札の上限より多くは来ない (Core が上限を守る) が、来ても枠の数までだけ出す
            shownCount = Math.Min(hand.Count, slots.Length);
            selectedIndex = selected < shownCount ? selected : -1;
            if (hoveredIndex >= shownCount) hoveredIndex = -1;
            for (int i = 0; i < slots.Length; i++)
            {
                HandCardView slot = slots[i];
                if (slot == null) continue;
                bool visible = i < shownCount;
                // 表示が変わるときだけ切り替える (同じ値でも SetActive は階層の通知を起こすため)
                if (slot.gameObject.activeSelf != visible) slot.gameObject.SetActive(visible);
                if (!visible) continue;
                slot.SetCard(hand[i]);
                slot.SetUsable(usabilities[i] == CardUsability.Usable);
                slot.SetSelected(i == selectedIndex);
            }
            if (useButton != null)
            {
                bool showButton = selectedIndex >= 0;
                if (useButton.gameObject.activeSelf != showButton) useButton.gameObject.SetActive(showButton);
                if (showButton) useButton.interactable = usabilities[selectedIndex] == CardUsability.Usable;
            }
            Relayout();
        }

        /// <summary>手札を消す (試合がないあいだ、試合が終わったあと) 作ったカードは消さずに残す</summary>
        public void Hide()
        {
            if (canvas != null) canvas.enabled = false;
            shownCount = 0;
            selectedIndex = -1;
            hoveredIndex = -1;
            draggingIndex = -1;
            foreach (HandCardView slot in slots)
            {
                if (slot == null) continue;
                slot.ClearCard();
                if (slot.gameObject.activeSelf) slot.gameObject.SetActive(false);
            }
            if (useButton != null && useButton.gameObject.activeSelf) useButton.gameObject.SetActive(false);
            if (stopButton != null && stopButton.gameObject.activeSelf) stopButton.gameObject.SetActive(false);
            if (backButton != null && backButton.gameObject.activeSelf) backButton.gameObject.SetActive(false);
        }

        /// <summary>
        /// 行き先を選ぶ段階の間だけ「戻る」を出し、「使用する」を隠す (Issue #130、docs/decisions/0035) <see cref="Show"/> のあとに呼ぶ
        /// </summary>
        /// <param name="choosing">行き先を選ぶ段階なら true</param>
        public void SetChoosingDestination(bool choosing)
        {
            if (choosing && useButton != null && useButton.gameObject.activeSelf) useButton.gameObject.SetActive(false);
            if (backButton == null) return;
            if (backButton.gameObject.activeSelf != choosing) backButton.gameObject.SetActive(choosing);
            if (choosing) PlaceCenterButton((RectTransform)backButton.transform);
        }

        /// <summary>
        /// 続きの移動 (千鳥足の行軍の 2 回目) を選ぶ間だけ「ここで止める」を出す (Issue #130) 手札を出し直すとき (<see cref="Show"/> のあと) に、操作の結果を反映するときにだけ呼ぶ
        /// </summary>
        /// <param name="following">続きの移動を選ぶ途中なら true</param>
        public void SetFollowUp(bool following)
        {
            if (stopButton == null) return;
            if (stopButton.gameObject.activeSelf != following) stopButton.gameObject.SetActive(following);
            if (following) PlaceCenterButton((RectTransform)stopButton.transform);
        }

        /// <summary>選んだカードの代わりに、手札の真ん中の上にボタンを置く 位置の計算は「使用する」ボタンと同じ</summary>
        /// <param name="button">置くボタン</param>
        private void PlaceCenterButton(RectTransform button)
        {
            float cardHeight = cardPrefab != null ? ((RectTransform)cardPrefab.transform).rect.height : 0f;
            button.anchoredPosition = new Vector2(0f, GetLayout().GetUseButtonY(baseY, cardHeight, useButtonGap, button.rect.height));
            button.SetAsLastSibling();
        }

        /// <summary>マウスが乗っているカードを決めて飛び出させる 撮影のプレビューが、乗せた状態を作るのにも使う</summary>
        /// <param name="index">乗っているカードの添え字 乗っていなければ -1</param>
        public void SetHovered(int index)
        {
            int next = index >= 0 && index < shownCount ? index : -1;
            if (next == hoveredIndex) return;
            hoveredIndex = next;
            Relayout();
        }

        /// <summary>カードにマウスが乗ったとき ドラッグ中は並びを動かさない</summary>
        /// <param name="index">カードの添え字</param>
        internal void OnCardPointerEnter(int index)
        {
            if (draggingIndex >= 0) return;
            SetHovered(index);
        }

        /// <summary>カードからマウスが離れたとき 乗っていたカードなら下げる</summary>
        /// <param name="index">カードの添え字</param>
        internal void OnCardPointerExit(int index)
        {
            if (draggingIndex >= 0 || index != hoveredIndex) return;
            SetHovered(-1);
        }

        /// <summary>カードがクリックされたとき 左は選ぶ、右は選びを解く</summary>
        /// <param name="index">カードの添え字</param>
        /// <param name="button">押されたボタン</param>
        internal void OnCardClicked(int index, PointerEventData.InputButton button)
        {
            if (button == PointerEventData.InputButton.Right) CancelRequested?.Invoke();
            else if (button == PointerEventData.InputButton.Left) CardClicked?.Invoke(index);
        }

        /// <summary>カードのドラッグが始まったとき ほかのカードの手前に出して、持ち主に知らせる</summary>
        /// <param name="index">カードの添え字</param>
        /// <param name="eventData">ポインターの情報</param>
        internal void OnCardBeginDrag(int index, PointerEventData eventData)
        {
            if (index >= shownCount || eventData.button != PointerEventData.InputButton.Left) return;
            draggingIndex = index;
            slots[index].Rect.SetAsLastSibling();
            DragStarted?.Invoke(index);
            // ポインターの位置にカードの真ん中が来るよう、飛び出しを戻してから動かす
            slots[index].SetRaise(0f);
            MoveToPointer(index, eventData);
        }

        /// <summary>ドラッグ中にポインターが動いたとき カードをポインターの位置に動かす</summary>
        /// <param name="index">カードの添え字</param>
        /// <param name="eventData">ポインターの情報</param>
        internal void OnCardDrag(int index, PointerEventData eventData)
        {
            if (index != draggingIndex) return;
            MoveToPointer(index, eventData);
        }

        /// <summary>
        /// ドラッグしたカードが落とされたとき 帯より上なら使う、帯の中なら取り消すとして持ち主に知らせる (#26 のユーザーの判断)
        /// 判定は <see cref="HandLayout.IsUseDrop"/> 線は帯の上の縁と飛び出したカードの上の縁の高いほう (<see cref="HandLayout.GetUseLine"/>)
        /// カードは並びの位置に戻し、そのあとの表示は持ち主が <see cref="Show"/> で直す
        /// </summary>
        /// <param name="index">カードの添え字</param>
        /// <param name="eventData">ポインターの情報</param>
        internal void OnCardEndDrag(int index, PointerEventData eventData)
        {
            if (index != draggingIndex) return;
            draggingIndex = -1;
            float useLine = GetLayout().GetUseLine(cardRoot.rect.height, baseY, slots[index].Rect.rect.height);
            bool use = TryGetLocalPoint(eventData, out Vector2 local) && HandLayout.IsUseDrop(local.y, useLine);
            hoveredIndex = -1;
            Relayout();
            DragEnded?.Invoke(index, use);
        }

        /// <summary>「使用する」ボタンが押されたとき</summary>
        private void OnUseClicked()
        {
            UseRequested?.Invoke();
        }

        /// <summary>「戻る」ボタンが押されたとき</summary>
        private void OnBackClicked()
        {
            BackRequested?.Invoke();
        }

        /// <summary>「ここで止める」ボタンが押されたとき</summary>
        private void OnStopClicked()
        {
            StopRequested?.Invoke();
        }

        /// <summary>ドラッグしているカードを、ポインターの位置に動かす</summary>
        /// <param name="index">カードの添え字</param>
        /// <param name="eventData">ポインターの情報</param>
        private void MoveToPointer(int index, PointerEventData eventData)
        {
            if (TryGetLocalPoint(eventData, out Vector2 local)) slots[index].Rect.anchoredPosition = local;
        }

        /// <summary>ポインターの画面の位置を、帯の中の位置 (下の辺の真ん中が 0) に直す</summary>
        /// <param name="eventData">ポインターの情報</param>
        /// <param name="local">帯の中の位置</param>
        /// <returns>直せたら true</returns>
        private bool TryGetLocalPoint(PointerEventData eventData, out Vector2 local)
        {
            // Screen Space - Camera の Canvas なので、押したときのカメラで画面の位置を帯の平面に写す
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(cardRoot, eventData.position, eventData.pressEventCamera, out local);
        }

        /// <summary>
        /// カードの位置と重なりの順を、今の枚数・選び・マウスの位置に合わせる 「使用する」ボタンも選んだカードの上に動かす
        /// 位置は <see cref="HandLayout"/> が求める ドラッグ中のカードはポインターに付いているので動かさない
        /// </summary>
        private void Relayout()
        {
            if (shownCount == 0) return;
            HandLayout hand = GetLayout();
            for (int i = 0; i < shownCount; i++)
            {
                HandCardView slot = slots[i];
                if (slot == null) continue;
                // 重なりは左のカードが奥 飛び出したカードは下で手前に出す
                slot.Rect.SetSiblingIndex(i);
                if (i == draggingIndex) continue;
                bool raised = i == hoveredIndex || i == selectedIndex;
                // 当たり判定の根は並びの位置に置いたまま、見た目だけを飛び出させる (HandCardView の visual の説明)
                slot.Rect.anchoredPosition = new Vector2(hand.GetX(i, shownCount), baseY);
                slot.SetRaise(hand.GetY(raised));
            }
            // 選んだカード、マウスが乗ったカード、ドラッグ中のカードの順に手前へ出す (後ほど手前)
            BringToFront(selectedIndex);
            BringToFront(hoveredIndex);
            BringToFront(draggingIndex);
            if (useButton != null && selectedIndex >= 0 && slots[selectedIndex] != null)
            {
                RectTransform card = slots[selectedIndex].Rect;
                RectTransform button = (RectTransform)useButton.transform;
                float y = hand.GetUseButtonY(baseY, card.rect.height, useButtonGap, button.rect.height);
                button.anchoredPosition = new Vector2(hand.GetX(selectedIndex, shownCount), y);
                button.SetAsLastSibling();
            }
        }

        /// <summary>カードをほかのカードより手前に出す</summary>
        /// <param name="index">カードの添え字 -1 なら何もしない</param>
        private void BringToFront(int index)
        {
            if (index >= 0 && index < shownCount && slots[index] != null) slots[index].Rect.SetAsLastSibling();
        }

        /// <summary>並べ方の計算を返す インスペクターの値と Prefab のカードの幅から、初めて使うときに作る</summary>
        /// <returns>並べ方</returns>
        private HandLayout GetLayout()
        {
            if (layout != null) return layout;
            float cardWidth = cardPrefab != null ? ((RectTransform)cardPrefab.transform).rect.width : cardSpacing;
            layout = new HandLayout(cardWidth, cardSpacing, Mathf.Max(maxWidth, cardWidth), hoverRaise);
            return layout;
        }

        /// <summary>作ったカードがすべて残っているか 撮影のプレビューの片付けで外から消されたときに、作り直しが要るかを判断する</summary>
        /// <returns>カードがあり、どれも消えていなければ true</returns>
        private bool AllSlotsAlive()
        {
            if (slots.Length == 0) return false;
            foreach (HandCardView slot in slots)
            {
                if (slot == null) return false;
            }
            return true;
        }

        /// <summary>作ったカードをすべて消す 手札の上限が変わったときと、外から一部が消されたときだけ使う</summary>
        private void DestroySlots()
        {
            foreach (HandCardView slot in slots)
            {
                if (slot == null) continue;
                // 編集中 (Editor のプレビュー) は Destroy が使えないので DestroyImmediate を使う
                if (Application.isPlaying) Destroy(slot.gameObject);
                else DestroyImmediate(slot.gameObject);
            }
            slots = Array.Empty<HandCardView>();
            shownCount = 0;
        }
    }
}
