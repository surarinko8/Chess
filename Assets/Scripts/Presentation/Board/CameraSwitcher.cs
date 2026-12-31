using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using UnityEngine;

namespace Chess.Presentation.Board
{
    /// <summary>
    /// 1P 用と 2P 用の 2 つのカメラのうち、映す方を切り替える (Issue #145、docs/decisions/0038)。
    /// 開発用の交互操作 (Issue #14) で、手番の人が反対側から盤を見られるようにする。どちらにするかは呼び出し側 (<see cref="Chess.Presentation.Match.MatchSession"/>) が決める。
    /// <para>
    /// 切り替えは手番・初期配置の人が変わったときの 1 回だけで、毎フレームの処理はない (docs/decisions/0012)。
    /// 映していない方のカメラは、エディタでは Display 2 に映し、ビルドでは描かない (HDRP で 2 つ描くと重いため)。
    /// AudioListener と Physics Raycaster は映している方だけ有効にし、AudioListener の重複と、クリックの二重検出を防ぐ。
    /// UI の Canvas (Screen Space - Camera、docs/architecture.md) は映している方のカメラに付け替え、どちらの視点でも UI が出る。
    /// </para>
    /// <para>視点の種類 (斜め・真上) の切り替えは、映している方の <see cref="CameraRig"/> に任せる。どちらのカメラでも同じ種類の視点を持つ。</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraSwitcher : MonoBehaviour
    {
        /// <summary>1 人分のカメラと、それに付いている部品。参照は Editor のセットアップが入れる (Find 系を使わないため)。</summary>
        [System.Serializable]
        public sealed class ViewpointCamera
        {
            /// <summary>視点 (斜め・真上) を切り替える部品。</summary>
            public CameraRig rig;

            /// <summary>映すカメラ。</summary>
            public Camera camera;

            /// <summary>音を聞く部品。シーンに有効なものが 2 つにならないよう、映している方だけ有効にする。</summary>
            public AudioListener listener;

            /// <summary>クリックの当たり判定 (Physics Raycaster) 。映していない方は無効にする。</summary>
            public Behaviour raycaster;
        }

        /// <summary>1P のカメラ。</summary>
        [SerializeField]
        private ViewpointCamera player1 = new ViewpointCamera();

        /// <summary>2P のカメラ。盤の反対側にある。</summary>
        [SerializeField]
        private ViewpointCamera player2 = new ViewpointCamera();

        /// <summary>映しているカメラに付け替える UI の Canvas (Screen Space - Camera)。</summary>
        [SerializeField]
        private Canvas[] uiCanvases = new Canvas[0];

        /// <summary>今映している人。まだ一度も切り替えていなければ null。</summary>
        private PlayerSide? current;

        /// <summary>今映している人。</summary>
        public PlayerSide Viewer => current ?? PlayerSide.Player1;

        /// <summary>映している方の視点を、滑らかに切り替える。</summary>
        /// <param name="view">視点の種類。</param>
        public void SetView(CameraViewKind view)
        {
            ViewpointCamera active = Get(Viewer);
            if (active.rig != null) active.rig.SetView(view);
        }

        /// <summary>
        /// 映す人と視点の種類を指定する。人が変わったときは、新しく映す方をすぐ指定の視点にし、カメラ・音・クリック・UI を切り替える。
        /// 人が同じなら、視点の種類だけを滑らかに切り替える (<paramref name="immediate"/> が true ならすぐ)。
        /// </summary>
        /// <param name="viewer">映す人。</param>
        /// <param name="view">視点の種類。</param>
        /// <param name="immediate">補間せずにすぐ切り替えるか。</param>
        public void Show(PlayerSide viewer, CameraViewKind view, bool immediate)
        {
            bool changed = !current.HasValue || current.Value != viewer;
            if (changed)
            {
                current = viewer;
                Apply(viewer);
            }
            CameraRig rig = Get(viewer).rig;
            if (rig == null) return;
            // 新しく映すカメラは、引き渡しの演出なしですぐ指定の視点にする (docs/decisions/0038)
            if (immediate || changed) rig.SnapTo(view);
            else rig.SetView(view);
        }

        /// <summary>
        /// 1P のカメラを映し、両方のカメラを斜めに戻す。Editor のプレビューが、シーンに保存される状態 (1P で斜め) に戻すのに使う。
        /// </summary>
        public void ResetToPlayer1()
        {
            if (player2.rig != null) player2.rig.SnapTo(CameraViewKind.Oblique);
            current = null;
            Show(PlayerSide.Player1, CameraViewKind.Oblique, true);
        }

        /// <summary>人に対応するカメラを返す。</summary>
        /// <param name="viewer">人。</param>
        /// <returns>そのカメラ。</returns>
        private ViewpointCamera Get(PlayerSide viewer)
        {
            return viewer == PlayerSide.Player2 ? player2 : player1;
        }

        /// <summary>映す人のカメラを有効にし、もう一方を止めて、UI を映す方のカメラに付け替える。</summary>
        /// <param name="viewer">映す人。</param>
        private void Apply(PlayerSide viewer)
        {
            ApplyTo(player1, viewer == PlayerSide.Player1);
            ApplyTo(player2, viewer == PlayerSide.Player2);

            Camera active = Get(viewer).camera;
            for (int i = 0; i < uiCanvases.Length; i++)
            {
                if (uiCanvases[i] != null) uiCanvases[i].worldCamera = active;
            }
        }

        /// <summary>1 つのカメラを映す・映さないの状態にする。</summary>
        /// <param name="target">対象のカメラ。</param>
        /// <param name="active">映すか。</param>
        private static void ApplyTo(ViewpointCamera target, bool active)
        {
            if (target.camera != null)
            {
                // MainCamera タグは映している方に付ける (Camera.main や撮影が映している方を指す)
                target.camera.gameObject.tag = active ? "MainCamera" : "Untagged";
#if UNITY_EDITOR
                // エディタでは映していない方を Display 2 に映す (Game ビューの Display を替えると見られる)
                target.camera.enabled = true;
                target.camera.targetDisplay = active ? 0 : 1;
#else
                // ビルドでは映していない方を描かない (HDRP で 2 つ描くと重い、docs/decisions/0012)
                target.camera.enabled = active;
                target.camera.targetDisplay = 0;
#endif
            }
            if (target.listener != null) target.listener.enabled = active;
            if (target.raycaster != null) target.raycaster.enabled = active;
        }
    }
}
