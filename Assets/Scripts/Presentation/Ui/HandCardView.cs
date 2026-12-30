using Chess.Core.Cards;
using Chess.Presentation.Layout;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Chess.Presentation.Ui
{
    /// <summary>
    /// 手札のカード 1 枚の表示と、そのカードへのポインターの操作の受け口 (Issue #26)
    /// 名前・コスト・種類を出し、種類ごとに地の色を変える 使えないカードは暗く、選んだカードは縁を出す
    /// <para>
    /// docs/decisions/0013、0017 により、見た目は Prefab (Assets/Prefabs/Ui/HandCard.prefab) に置き、ここでは文字・色・表示の切り替えだけを行う
    /// カードの枠・色・フォントはこの Prefab の 1 か所にまとめておき、画面のデザイン (#99) が決まったら Prefab を差し替える
    /// 手札の上限の枚数だけ試合の始めに作って使い回し (<see cref="HandView.Build"/>)、操作のたびに作らない
    /// </para>
    /// <para>
    /// マウスを乗せる・クリック・ドラッグは EventSystem の通知で受け、手札の並び (<see cref="HandView"/>) に添え字を付けて渡すだけにする
    /// 毎フレームの処理 (Update) は持たない (docs/decisions/0012) ドラッグ中の位置も通知 (OnDrag) が来たときだけ動かす
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HandCardView : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>
        /// 見た目 (地・文字・縁) をまとめた子 飛び出すときはこれだけを上に動かし、当たり判定を持つ自分 (根) は動かさない
        /// 根ごと動かすと、カードの下の端にあったマウスがカードから外れて下がり、また乗って上がる、を繰り返すため
        /// </summary>
        [SerializeField]
        private RectTransform visual;

        /// <summary>カードの名前の文字</summary>
        [SerializeField]
        private TMP_Text nameText;

        /// <summary>コストの文字 (数字だけ)</summary>
        [SerializeField]
        private TMP_Text costText;

        /// <summary>種類の文字 (攻撃・移動補助・回復・特殊)</summary>
        [SerializeField]
        private TMP_Text kindText;

        /// <summary>カードの地 種類ごとに色を変える</summary>
        [SerializeField]
        private Image background;

        /// <summary>選んだカードに出す縁 地の後ろに少し大きく置いておき、選んだときだけ描く</summary>
        [SerializeField]
        private Image selectedFrame;

        /// <summary>
        /// 使えないカードに重ねる半透明の黒い板 見た目の一番手前に置き、使えないときだけ描く
        /// 全体の透明度で薄くすると後ろの盤が透けて見えるので、黒を重ねて暗くする
        /// </summary>
        [SerializeField]
        private Image dimOverlay;

        /// <summary>攻撃カードの地の色 (仮、#99 で決める)</summary>
        [SerializeField]
        private Color attackColor = new Color(0.55f, 0.22f, 0.18f, 1f);

        /// <summary>移動補助カードの地の色 (仮、#99 で決める)</summary>
        [SerializeField]
        private Color moveSupportColor = new Color(0.2f, 0.35f, 0.55f, 1f);

        /// <summary>回復カードの地の色 (仮、#99 で決める)</summary>
        [SerializeField]
        private Color healColor = new Color(0.22f, 0.45f, 0.28f, 1f);

        /// <summary>特殊カードの地の色 (仮、#99 で決める)</summary>
        [SerializeField]
        private Color specialColor = new Color(0.42f, 0.32f, 0.52f, 1f);

        /// <summary>操作を渡す先の手札の並び <see cref="Bind"/> の前は null</summary>
        private HandView owner;

        /// <summary>手札の中での添え字</summary>
        private int index;

        /// <summary>今出しているカード 同じカードなら文字を書き直さないために覚えておく</summary>
        private Card shownCard;

        /// <summary>カードの位置と大きさ UI の部品なので transform は必ず RectTransform</summary>
        public RectTransform Rect => (RectTransform)transform;

        /// <summary>操作を渡す先と、手札の中での添え字を決める 作ったときに 1 回だけ呼ぶ</summary>
        /// <param name="handView">手札の並び</param>
        /// <param name="slotIndex">添え字</param>
        public void Bind(HandView handView, int slotIndex)
        {
            owner = handView;
            index = slotIndex;
        }

        /// <summary>出すカードを決める 前と同じカードなら何もしない (カードの値は変わらないので、替わったときだけ文字を直す、docs/decisions/0012)</summary>
        /// <param name="card">出すカード</param>
        public void SetCard(Card card)
        {
            if (ReferenceEquals(card, shownCard)) return;
            shownCard = card;
            CardFace face = CardFace.From(card);
            if (nameText != null) nameText.text = face.Name;
            if (costText != null) costText.text = face.CostText;
            if (kindText != null) kindText.text = face.KindText;
            if (background != null) background.color = ColorOf(card.Kind);
        }

        /// <summary>見た目を、並びの位置から上に動かす (飛び出し)</summary>
        /// <param name="height">動かす高さ 0 なら並びの位置</param>
        public void SetRaise(float height)
        {
            if (visual != null) visual.anchoredPosition = new Vector2(0f, height);
        }

        /// <summary>使えるかに合わせて明るさを変える</summary>
        /// <param name="usable">使えるなら true</param>
        public void SetUsable(bool usable)
        {
            if (dimOverlay != null) dimOverlay.enabled = !usable;
        }

        /// <summary>選んでいるかに合わせて縁を出す</summary>
        /// <param name="selected">選んでいるなら true</param>
        public void SetSelected(bool selected)
        {
            if (selectedFrame != null) selectedFrame.enabled = selected;
        }

        /// <summary>出しているカードを忘れる 次の <see cref="SetCard"/> で必ず書き直す (撮影のプレビューの片付けのあとなど)</summary>
        public void ClearCard()
        {
            shownCard = null;
        }

        /// <summary>種類ごとの地の色を返す</summary>
        /// <param name="kind">種類</param>
        /// <returns>地の色</returns>
        private Color ColorOf(CardKind kind)
        {
            switch (kind)
            {
                case CardKind.Attack: return attackColor;
                case CardKind.MoveSupport: return moveSupportColor;
                case CardKind.Heal: return healColor;
                default: return specialColor;
            }
        }

        /// <summary>マウスが乗ったことを手札の並びに知らせる (カードを飛び出させる)</summary>
        /// <param name="eventData">ポインターの情報</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (owner != null) owner.OnCardPointerEnter(index);
        }

        /// <summary>マウスが離れたことを手札の並びに知らせる</summary>
        /// <param name="eventData">ポインターの情報</param>
        public void OnPointerExit(PointerEventData eventData)
        {
            if (owner != null) owner.OnCardPointerExit(index);
        }

        /// <summary>クリックを手札の並びに知らせる 左クリックは選ぶ、右クリックは選びを解く</summary>
        /// <param name="eventData">ポインターの情報</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            // uGUI は押したものとドラッグしているものが同じカードだとクリックの資格を外さず、離したときに「クリック → 落とす → ドラッグの終わり」の順で届く
            // ここでクリックとして扱うと、ドラッグで選んだカードの選びが解けて (Toggle)、ドラッグの終わりで使えなくなるので、ドラッグのあとのクリックは無視する
            if (eventData.dragging) return;
            if (owner != null) owner.OnCardClicked(index, eventData.button);
        }

        /// <summary>ドラッグの始まりを手札の並びに知らせる</summary>
        /// <param name="eventData">ポインターの情報</param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (owner != null) owner.OnCardBeginDrag(index, eventData);
        }

        /// <summary>ドラッグ中の移動を手札の並びに知らせる (ポインターが動いたときだけ呼ばれる)</summary>
        /// <param name="eventData">ポインターの情報</param>
        public void OnDrag(PointerEventData eventData)
        {
            if (owner != null) owner.OnCardDrag(index, eventData);
        }

        /// <summary>ドラッグの終わり (落とした位置) を手札の並びに知らせる</summary>
        /// <param name="eventData">ポインターの情報</param>
        public void OnEndDrag(PointerEventData eventData)
        {
            if (owner != null) owner.OnCardEndDrag(index, eventData);
        }
    }
}
