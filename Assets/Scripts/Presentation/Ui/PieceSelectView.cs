using System;
using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chess.Presentation.Ui
{
    /// <summary>
    /// 駒の選択の画面 (Issue #83) 1 つの画面に 1P と 2P の列を並べ、それぞれが 6 種類の駒から 1 つずつ選ぶ
    /// 選んだ駒のデッキタイプと戦い方は、その列の下に出す 両方選ぶと「対戦開始」を押せる
    /// <para>
    /// docs/decisions/0013、0017 により、Canvas・ボタン・文字は Prefab (Assets/Prefabs/Ui/PieceSelectUi.prefab) に置いておき、
    /// ここでは選ばれた印と文字の差し替えだけを、操作のあったときだけ行う 毎フレームの処理 (Update) は持たない (docs/decisions/0012)
    /// 選択の値は <see cref="PieceSelectState"/>、文言は <see cref="PieceCatalog"/> が持つ 見た目は仮 (#99 で決める)
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PieceSelectView : MonoBehaviour
    {
        /// <summary>選ばれていない駒のボタンの色</summary>
        private static readonly Color NormalColor = new Color(0.25f, 0.27f, 0.32f, 1f);

        /// <summary>選ばれた駒のボタンの色</summary>
        private static readonly Color SelectedColor = new Color(0.2f, 0.55f, 0.9f, 1f);

        /// <summary>1P の駒のボタン <see cref="PieceCatalog.All"/> と同じ順</summary>
        [SerializeField]
        private Button[] player1Buttons;

        /// <summary>2P の駒のボタン <see cref="PieceCatalog.All"/> と同じ順</summary>
        [SerializeField]
        private Button[] player2Buttons;

        /// <summary>1P の選んだ駒の見出し (駒の名前とデッキタイプ)</summary>
        [SerializeField]
        private TMP_Text player1Title;

        /// <summary>1P の選んだ駒の戦い方</summary>
        [SerializeField]
        private TMP_Text player1Detail;

        /// <summary>2P の選んだ駒の見出し</summary>
        [SerializeField]
        private TMP_Text player2Title;

        /// <summary>2P の選んだ駒の戦い方</summary>
        [SerializeField]
        private TMP_Text player2Detail;

        /// <summary>「対戦開始」ボタン 両方選ぶまでは押せない</summary>
        [SerializeField]
        private Button startButton;

        /// <summary>選んだ駒を持つ</summary>
        private readonly PieceSelectState state = new PieceSelectState();

        /// <summary>「対戦開始」が押されたときに、選んだ 1P と 2P の駒とともに呼ばれる シーンを移る処理は受け取った側が行う</summary>
        public event Action<PieceKind, PieceKind> StartRequested;

        /// <summary>
        /// 作られたときに、ボタンを 1 回だけ結び、表示を今の選択に合わせる
        /// ボタンはこの画面の子で、画面と一緒に消えるので、外す処理はない
        /// </summary>
        private void Awake()
        {
            Bind(player1Buttons, PlayerSide.Player1);
            Bind(player2Buttons, PlayerSide.Player2);
            if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
            Refresh();
        }

        /// <summary>駒を選ぶ ボタンの押下と、撮影のプレビュー (Editor) の両方から呼ぶ</summary>
        /// <param name="side">選ぶプレイヤー</param>
        /// <param name="kind">選ぶ駒</param>
        public void Select(PlayerSide side, PieceKind kind)
        {
            state.Select(side, kind);
            Refresh();
        }

        /// <summary>両者の選択を消して、何も選んでいない表示に戻す 撮影のプレビューが、保存される状態に戻すために使う</summary>
        public void ClearSelection()
        {
            state.Clear();
            Refresh();
        }

        /// <summary>ボタンのクリックを結ぶ ボタンの並びは <see cref="PieceCatalog.All"/> の順</summary>
        /// <param name="buttons">ボタン null や足りないときは何もしない</param>
        /// <param name="side">ボタンの持ち主</param>
        private void Bind(Button[] buttons, PlayerSide side)
        {
            if (buttons == null) return;
            for (int i = 0; i < buttons.Length && i < PieceCatalog.All.Count; i++)
            {
                if (buttons[i] == null) continue;
                PieceKind kind = PieceCatalog.All[i].Kind;
                buttons[i].onClick.AddListener(() => Select(side, kind));
            }
        }

        /// <summary>「対戦開始」が押されたとき 両方選んでいれば知らせる</summary>
        private void OnStartClicked()
        {
            if (!state.IsReady) return;
            StartRequested?.Invoke(state.Get(PlayerSide.Player1).Value, state.Get(PlayerSide.Player2).Value);
        }

        /// <summary>選んだ印・詳細の文字・開始ボタンの押せるかを、今の選択に合わせる 操作のあったときだけ呼ぶ</summary>
        private void Refresh()
        {
            RefreshColumn(player1Buttons, player1Title, player1Detail, state.Get(PlayerSide.Player1));
            RefreshColumn(player2Buttons, player2Title, player2Detail, state.Get(PlayerSide.Player2));
            if (startButton != null) startButton.interactable = state.IsReady;
        }

        /// <summary>1 つの列を合わせる</summary>
        /// <param name="buttons">列のボタン</param>
        /// <param name="title">見出しの文字</param>
        /// <param name="detail">戦い方の文字</param>
        /// <param name="selected">選んだ駒 まだなら null</param>
        private static void RefreshColumn(Button[] buttons, TMP_Text title, TMP_Text detail, PieceKind? selected)
        {
            if (buttons != null)
            {
                for (int i = 0; i < buttons.Length && i < PieceCatalog.All.Count; i++)
                {
                    if (buttons[i] == null || buttons[i].image == null) continue;
                    buttons[i].image.color = selected.HasValue && PieceCatalog.All[i].Kind == selected.Value ? SelectedColor : NormalColor;
                }
            }
            if (selected.HasValue)
            {
                PieceProfile profile = PieceCatalog.Get(selected.Value);
                if (title != null) title.text = profile.TitleText();
                if (detail != null) detail.text = profile.PlayStyle;
            }
            else
            {
                if (title != null) title.text = "駒を選んでください";
                if (detail != null) detail.text = string.Empty;
            }
        }
    }
}
