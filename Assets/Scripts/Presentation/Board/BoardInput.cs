using Chess.Presentation.Layout;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Chess.Presentation.Board
{
    /// <summary>
    /// 盤へのクリック (マウス・タッチ) を、「マスが選ばれた」という出来事に直して <see cref="ISquareSelectionHandler"/> に渡す入力 (Issue #25)。
    /// 移動モードなどの操作の中身は知らない (docs/decisions/0011)。
    /// <para>
    /// docs/decisions/0011 により、入力は EventSystem + Physics Raycaster + IPointerClickHandler で受ける。
    /// 盤を覆う Collider を 1 つだけ置き、当たった点を <see cref="BoardLayout.TryGetSquareAt"/> でマスに直す
    /// (マスごとに Collider を置かないので軽く、マスの境界の扱いは Unity に依存せずテストできる)。
    /// Collider は盤より少し大きくしておき、盤の周りのクリックは「選択の取り消し」として伝える。
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class BoardInput : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>
        /// マスの位置の基準になる Transform (BoardView と同じもの)。クリックした点をこの Transform のローカル座標に直して、マスを求める。
        /// 未設定なら、このオブジェクトの親を使う。
        /// </summary>
        [SerializeField]
        [Tooltip("マスの位置の基準 (BoardView の Transform)。未設定なら親。")]
        private Transform boardRoot;

        /// <summary>選ばれたマスの届け先。<see cref="Configure"/> で渡されるまでは null で、そのあいだのクリックは無視する。</summary>
        private ISquareSelectionHandler handler;

        /// <summary>盤の列の数。</summary>
        private int boardWidth;

        /// <summary>盤の行の数。</summary>
        private int boardHeight;

        /// <summary>
        /// 届け先と盤の広さを設定する。盤の広さは GameConfig で決まる (Q-01) ので、コンポーネント側には持たず、試合の状態から渡す。
        /// </summary>
        /// <param name="selectionHandler">選ばれたマスの届け先。null なら入力を無視する。</param>
        /// <param name="width">盤の列の数。</param>
        /// <param name="height">盤の行の数。</param>
        public void Configure(ISquareSelectionHandler selectionHandler, int width, int height)
        {
            handler = selectionHandler;
            boardWidth = width;
            boardHeight = height;
        }

        /// <summary>
        /// クリックされたときに呼ばれる。左クリック (タッチ) の点をマスに直して伝える。
        /// 右クリックは、盤のどこでも選択の取り消しとして伝える (一般的な操作に合わせた。取り消しの操作は PR で確認する)。
        /// </summary>
        /// <param name="eventData">クリックの情報。当たった点 (ワールド座標) を含む。</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (handler == null) return;

            if (eventData.button == PointerEventData.InputButton.Right)
            {
                handler.OnSelectionCleared();
                return;
            }
            if (eventData.button != PointerEventData.InputButton.Left) return;

            Transform root = boardRoot != null ? boardRoot : transform.parent;
            if (root == null) root = transform;

            // Physics Raycaster が当てた点は、盤の Collider の上面のワールド座標。盤が動いたり回ったりしていても対応できるよう、ローカル座標に直す
            Vector3 local = root.InverseTransformPoint(eventData.pointerCurrentRaycast.worldPosition);
            if (BoardLayout.Standard.TryGetSquareAt(local.x, local.z, boardWidth, boardHeight, out var position))
            {
                handler.OnSquareSelected(position);
            }
            else
            {
                handler.OnSelectionCleared();
            }
        }
    }
}
