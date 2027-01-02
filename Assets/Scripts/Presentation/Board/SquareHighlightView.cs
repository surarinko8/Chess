using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Presentation.Layout;
using TMPro;
using UnityEngine;

namespace Chess.Presentation.Board
{
    /// <summary>
    /// 移動モードのときに、選んでいる駒のマスと、移動できるマスに半透明の青い板を重ねて見せる (Issue #25)。
    /// どのマスが移動できるかは Core の判定の結果を渡されるだけで、ここでは判断しない。
    /// <para>
    /// docs/decisions/0013 により、板は試合の始めに <see cref="Build"/> で盤のマスの数だけ Prefab から作り、各マスの上に置いておく。
    /// 選ぶたびに生成・破棄はせず、レンダラーの表示・非表示とマテリアルの差し替えだけを行う。
    /// 色の切り替えは MaterialPropertyBlock ではなくマテリアルの差し替えにした (MaterialPropertyBlock を使うと HDRP の SRP Batcher が効かなくなるため)。
    /// </para>
    /// <para>
    /// 色は、色覚の多様性に配慮した配色として広く使われている Okabe-Ito (Okabe &amp; Ito, "Color Universal Design") の青系から選ぶ。
    /// 移動できるマスは Sky Blue (#56B4E9)、選んでいる駒のマスはそれより濃い Blue (#0072B2)。
    /// 実際の色はマテリアル (Assets/Materials/Highlight) で決める。docs/decisions/0011 に決定の理由を書いた。
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SquareHighlightView : MonoBehaviour
    {
        /// <summary>板の大きさの、1マスに対する割合。少し小さくして、マスの境目が見えるようにする。</summary>
        private const float PanelRatio = 0.92f;

        /// <summary>
        /// 板の Prefab (Assets/Prefabs/Board/SquareHighlight.prefab)。上を向いた Quad で、Collider を持たない (盤のクリックを邪魔しない)。
        /// 生成したものから GetComponent しなくて済むよう、MeshRenderer として参照する。
        /// </summary>
        [SerializeField]
        private MeshRenderer panelPrefab;

        /// <summary>移動できるマスに重ねる板のマテリアル (Okabe-Ito の Sky Blue、半透明)。</summary>
        [SerializeField]
        private Material movableMaterial;

        /// <summary>コストが足りず払えない移動先のマスに重ねる板のマテリアル (灰色、半透明) 数字は出したまま、払えるマスと見分ける (#91)</summary>
        [SerializeField]
        private Material unaffordableMaterial;

        /// <summary>選んでいる駒のマスに重ねる板のマテリアル (Okabe-Ito の Blue、半透明)。</summary>
        [SerializeField]
        private Material selectedMaterial;

        /// <summary>
        /// 選んだ攻撃カードの範囲のマスに重ねる板のマテリアル (Okabe-Ito の Vermillion #D55E00、半透明、Issue #26)
        /// 移動の青と見分けられるよう、色相の離れた朱色にした
        /// </summary>
        [SerializeField]
        private Material rangeMaterial;

        /// <summary>
        /// 移動補助カードの行き先の候補のマスに重ねる板のマテリアル (Okabe-Ito の Bluish green #009E73、半透明、Issue #130)
        /// 移動の青・攻撃の範囲の朱色と色相の離れた青緑にした 候補は「選べるマス」なので、どちらとも見分けられるようにする 黄色 (#F0E442) は明るいマスに溶け込むのでやめた
        /// </summary>
        [SerializeField]
        private Material destinationMaterial;

        /// <summary>
        /// 板を盤の上面 (Y=0) からどれだけ浮かせるか。同じ高さだと盤の面と重なってちらつく (Z ファイティング) ため。
        /// </summary>
        [SerializeField]
        [Min(0.001f)]
        private float heightOffset = 0.01f;

        /// <summary>マスごとの板。添え字は 行 × 盤の幅 + 列。<see cref="Build"/> の前は空。</summary>
        private MeshRenderer[] panels = new MeshRenderer[0];

        /// <summary>
        /// 板ごとのコストの数字 添え字は <see cref="panels"/> と同じ 板の Prefab の子の TextMeshPro で、コストを出すマスだけ表示する (#91)
        /// 板の Prefab に文字がなければ要素は null で、数字は出さない
        /// </summary>
        private TMP_Text[] costTexts = new TMP_Text[0];

        /// <summary>板を作ったときの盤の列の数。</summary>
        private int boardWidth;

        /// <summary>板を作ったときの盤の行の数。</summary>
        private int boardHeight;

        /// <summary>今表示している板の添え字。消すときに全マスを調べなくて済むよう覚えておく。</summary>
        private readonly List<int> shownIndices = new List<int>();

        /// <summary>
        /// 盤のマスの数だけ板を作り、各マスの上に非表示で置く。試合の始めに1回呼ぶ。
        /// 同じ広さで作ってあれば何もしない。広さが違えば作り直す。
        /// </summary>
        /// <param name="width">盤の列の数。1 以上。</param>
        /// <param name="height">盤の行の数。1 以上。</param>
        /// <exception cref="System.ArgumentOutOfRangeException">広さが 0 以下のとき。</exception>
        public void Build(int width, int height)
        {
            if (width <= 0) throw new System.ArgumentOutOfRangeException(nameof(width), width, "盤の列の数は 1 以上。");
            if (height <= 0) throw new System.ArgumentOutOfRangeException(nameof(height), height, "盤の行の数は 1 以上。");
            if (width == boardWidth && height == boardHeight && AllPanelsAlive()) return;
            if (panelPrefab == null)
            {
                Debug.LogWarning($"板の Prefab が {nameof(SquareHighlightView)} に設定されていないため、強調表示を出しません。", this);
                return;
            }

            DestroyPanels();
            boardWidth = width;
            boardHeight = height;
            panels = new MeshRenderer[width * height];
            costTexts = new TMP_Text[width * height];

            BoardLayout layout = BoardLayout.Standard;
            float size = layout.SquareSize * PanelRatio;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var position = new BoardPosition(x, y);
                    // 向き (上を向ける回転) は Prefab が持つ。位置と大きさは盤の取り決め (BoardLayout) から決める
                    MeshRenderer panel = Instantiate(panelPrefab, transform);
                    panel.name = $"Highlight {position}";
                    (float cx, float cz) = layout.GetSquareCenter(position);
                    panel.transform.localPosition = new Vector3(cx, heightOffset, cz);
                    panel.transform.localScale = new Vector3(size, size, 1f);
                    // GameObject は有効のまま、レンダラーだけを止める。SetActive より切り替えが軽い (OnEnable などの通知や階層の更新が起きない)
                    panel.enabled = false;
                    panels[ToIndex(position)] = panel;
                    // 数字の文字は Prefab の子 作るときに 1 回だけ探し、以降は GetComponent しない
                    TMP_Text costText = panel.GetComponentInChildren<TMP_Text>(true);
                    if (costText != null) costText.enabled = false;
                    costTexts[ToIndex(position)] = costText;
                }
            }
        }

        /// <summary>
        /// 強調表示を出す。今の表示は置き換える。盤の外のマスは無視する。
        /// </summary>
        /// <param name="selectedPosition">選んでいる駒のマス。</param>
        /// <param name="moveSquares">光らせる移動先 (Core の判定の結果) マスごとにコストの数字を出し、払えないマスは別の色にする</param>
        public void Show(BoardPosition selectedPosition, IReadOnlyList<MoveSquare> moveSquares)
        {
            Hide();
            Enable(selectedPosition, selectedMaterial);
            for (int i = 0; i < moveSquares.Count; i++)
            {
                MoveSquare square = moveSquares[i];
                Enable(square.Position, square.IsAffordable ? movableMaterial : unaffordableMaterial);
                ShowCost(square.Position, square.Cost);
            }
        }

        /// <summary>
        /// 駒を置けるマスだけを強調表示する (初期配置、Issue #54)。選んでいる駒がないので、移動できるマスと同じ色で出す。
        /// 今の表示は置き換える。盤の外のマスは無視する。
        /// </summary>
        /// <param name="placeablePositions">置けるマス。</param>
        public void Show(IReadOnlyList<BoardPosition> placeablePositions)
        {
            Hide();
            for (int i = 0; i < placeablePositions.Count; i++)
            {
                Enable(placeablePositions[i], movableMaterial);
            }
        }

        /// <summary>
        /// 選んだ攻撃カードの範囲のマスだけを、範囲の色で強調表示する (Issue #26) 範囲は Core が求めたものを渡されるだけで、ここでは判断しない
        /// 今の表示は置き換える 盤の外のマスは無視する
        /// </summary>
        /// <param name="rangePositions">範囲のマス</param>
        public void ShowRange(IReadOnlyList<BoardPosition> rangePositions)
        {
            Hide();
            for (int i = 0; i < rangePositions.Count; i++)
            {
                Enable(rangePositions[i], rangeMaterial);
            }
        }

        /// <summary>
        /// 移動補助カードの行き先の候補のマスだけを、候補の色で強調表示する (Issue #130) 候補は Core が求めたものを渡されるだけで、ここでは判断しない
        /// 千鳥足の行軍の 2 回目の候補にも使う 今の表示は置き換える 盤の外のマスは無視する
        /// </summary>
        /// <param name="destinationPositions">行き先の候補のマス</param>
        public void ShowDestinations(IReadOnlyList<BoardPosition> destinationPositions)
        {
            Hide();
            for (int i = 0; i < destinationPositions.Count; i++)
            {
                Enable(destinationPositions[i], destinationMaterial);
            }
        }

        /// <summary>強調表示を消す。表示している板だけを非表示にする。</summary>
        public void Hide()
        {
            foreach (int index in shownIndices)
            {
                // 外から先に消されていることがある (Editor のプレビューの片付けなど)
                MeshRenderer panel = panels[index];
                if (panel != null) panel.enabled = false;
                TMP_Text costText = costTexts[index];
                if (costText != null) costText.enabled = false;
            }
            shownIndices.Clear();
        }

        /// <summary>
        /// マスの板の上に、コストの数字を出す 板を <see cref="Enable"/> で出したあとに呼ぶ 盤の外のマスは無視する
        /// 文字は数値をそのまま書き込み (SetText)、文字列を作らない (docs/decisions/0012)
        /// </summary>
        /// <param name="position">マス</param>
        /// <param name="cost">出すコスト</param>
        private void ShowCost(BoardPosition position, int cost)
        {
            if (position.X < 0 || position.X >= boardWidth || position.Y < 0 || position.Y >= boardHeight) return;
            TMP_Text costText = costTexts[ToIndex(position)];
            if (costText == null) return;
            costText.SetText("{0}", cost);
            costText.enabled = true;
        }

        /// <summary>マスの板を、指定のマテリアルで表示する。</summary>
        /// <param name="position">マス。</param>
        /// <param name="material">板のマテリアル。</param>
        private void Enable(BoardPosition position, Material material)
        {
            if (position.X < 0 || position.X >= boardWidth || position.Y < 0 || position.Y >= boardHeight) return;
            int index = ToIndex(position);
            MeshRenderer panel = panels[index];
            if (panel == null) return;
            // 同じマテリアルなら差し替えない (描画の設定の更新を起こさない)
            if (panel.sharedMaterial != material) panel.sharedMaterial = material;
            panel.enabled = true;
            shownIndices.Add(index);
        }

        /// <summary>マスから板の添え字を求める。</summary>
        /// <param name="position">盤の中のマス。</param>
        /// <returns>添え字。</returns>
        private int ToIndex(BoardPosition position) => position.Y * boardWidth + position.X;

        /// <summary>
        /// 作った板がすべて残っているか。Editor のプレビューの片付けで外から消されたときに、作り直しが要るかを判断する。
        /// </summary>
        /// <returns>板があり、どれも消えていなければ true。</returns>
        private bool AllPanelsAlive()
        {
            if (panels.Length == 0) return false;
            foreach (MeshRenderer panel in panels)
            {
                if (panel == null) return false;
            }
            return true;
        }

        /// <summary>作った板をすべて消す。盤の広さが変わったときだけ使う。</summary>
        private void DestroyPanels()
        {
            foreach (MeshRenderer panel in panels)
            {
                if (panel == null) continue;
                // 編集中 (Editor のプレビュー) は Destroy が使えないので DestroyImmediate を使う
                if (Application.isPlaying) Destroy(panel.gameObject);
                else DestroyImmediate(panel.gameObject);
            }
            panels = new MeshRenderer[0];
            costTexts = new TMP_Text[0];
            shownIndices.Clear();
            boardWidth = 0;
            boardHeight = 0;
        }
    }
}
