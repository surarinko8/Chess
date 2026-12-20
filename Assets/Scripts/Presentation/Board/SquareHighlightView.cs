using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Presentation.Layout;
using UnityEngine;

namespace Chess.Presentation.Board
{
    /// <summary>
    /// 移動モードのときに、選んでいる駒のマスと、移動できるマスに半透明の青い板を重ねて見せる (Issue #25)。
    /// どのマスが移動できるかは Core の判定の結果を渡されるだけで、ここでは判断しない。
    /// <para>
    /// 色は、色覚の多様性に配慮した配色として広く使われている Okabe-Ito (Okabe &amp; Ito, "Color Universal Design") の青系から選ぶ。
    /// 赤と緑の区別に頼らず、明るさと青みの違いで見分けられる。
    /// 移動できるマスは Sky Blue (#56B4E9)、選んでいる駒のマスはそれより濃い Blue (#0072B2)。
    /// 実際の色はマテリアル (Assets/Materials/Highlight) で決める。docs/decisions/0011 に決定の理由を書いた。
    /// </para>
    /// <para>
    /// docs/decisions/0010 と同じく、Play していなくても表示できるよう [ExecuteAlways] にし、
    /// 生成した板はシーンに保存しない (後片付けの共通処理は <see cref="GeneratedObjects"/>)。
    /// </para>
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class SquareHighlightView : MonoBehaviour
    {
        /// <summary>板の大きさの、1マスに対する割合。少し小さくして、マスの境目が見えるようにする。</summary>
        private const float PanelRatio = 0.92f;

        /// <summary>移動できるマスに重ねる板のマテリアル (Okabe-Ito の Sky Blue、半透明)。</summary>
        [SerializeField]
        private Material movableMaterial;

        /// <summary>選んでいる駒のマスに重ねる板のマテリアル (Okabe-Ito の Blue、半透明)。</summary>
        [SerializeField]
        private Material selectedMaterial;

        /// <summary>
        /// 板を盤の上面 (Y=0) からどれだけ浮かせるか。同じ高さだと盤の面と重なってちらつく (Z ファイティング) ため。
        /// </summary>
        [SerializeField]
        [Min(0.001f)]
        private float heightOffset = 0.01f;

        /// <summary>選んでいる駒のマス。何も表示していなければ null。</summary>
        private BoardPosition? selected;

        /// <summary>移動できるマス。表示していなければ空。</summary>
        private readonly List<BoardPosition> movable = new List<BoardPosition>();

        /// <summary>
        /// 強調表示を出す。今の表示は置き換える。
        /// </summary>
        /// <param name="selectedPosition">選んでいる駒のマス。</param>
        /// <param name="movablePositions">移動できるマス (Core の判定の結果)。</param>
        public void Show(BoardPosition selectedPosition, IReadOnlyList<BoardPosition> movablePositions)
        {
            selected = selectedPosition;
            movable.Clear();
            for (int i = 0; i < movablePositions.Count; i++)
            {
                movable.Add(movablePositions[i]);
            }
            if (isActiveAndEnabled) Rebuild();
        }

        /// <summary>強調表示を消す。</summary>
        public void Hide()
        {
            selected = null;
            movable.Clear();
            if (isActiveAndEnabled) Rebuild();
        }

        /// <summary>
        /// 有効になったときに、今の状態から板を作り直す。
        /// 試合の状態から Show が先に呼ばれていても (OnEnable の順序は決まっていない)、ここで表示される。
        /// </summary>
        private void OnEnable()
        {
            Rebuild();
        }

        /// <summary>
        /// 無効になったときに板を消す。GameObject を非アクティブにしている最中は子を消せない (Unity がエラーにする) ので、
        /// そのときは消さずに残し、次の OnEnable の Rebuild で消す (docs/decisions/0010)。
        /// </summary>
        private void OnDisable()
        {
            if (!gameObject.activeInHierarchy) return;
            GeneratedObjects.ClearChildren(transform);
        }

        /// <summary>破棄されるときにも消す。コンポーネントだけを外したときに板が取り残されるのを防ぐ。</summary>
        private void OnDestroy()
        {
            GeneratedObjects.ClearChildren(transform);
        }

        /// <summary>今の板を消し、状態に合わせて作り直す。</summary>
        private void Rebuild()
        {
            GeneratedObjects.ClearChildren(transform);
            if (selected == null) return;

            Spawn(selected.Value, selectedMaterial, "選択中");
            foreach (BoardPosition position in movable)
            {
                Spawn(position, movableMaterial, "移動先");
            }
        }

        /// <summary>マスの上に板を1枚置く。</summary>
        /// <param name="position">板を置くマス。</param>
        /// <param name="material">板のマテリアル。</param>
        /// <param name="label">オブジェクトの名前に付ける印。</param>
        private void Spawn(BoardPosition position, Material material, string label)
        {
            var panel = new GameObject($"{label} {position}");
            panel.transform.SetParent(transform, false);

            BoardLayout layout = BoardLayout.Standard;
            (float x, float z) = layout.GetSquareCenter(position);
            panel.transform.localPosition = new Vector3(x, heightOffset, z);

            // 組み込みの Quad は -Z を向いているので、X 軸まわりに 90 度回して上 (+Y) に向ける
            panel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float size = layout.SquareSize * PanelRatio;
            panel.transform.localScale = new Vector3(size, size, 1f);

            panel.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var meshRenderer = panel.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            // 板は影を落とさず受けない (薄い板の影は見た目のノイズになる)
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            GeneratedObjects.Mark(panel);
        }
    }
}
