using System.Collections;
using Chess.Presentation.Layout;
using UnityEngine;

namespace Chess.Presentation.Board
{
    /// <summary>
    /// カメラの視点 (斜め見下ろし・真上) を切り替える (Issue #41、Issue #15)。
    /// どの場面で切り替えるかは呼び出し側が決め、<see cref="SetView"/> で視点の種類を指定する。
    /// <para>
    /// docs/decisions/0014 により、Cinemachine は使わず自前で補間する。補間の計算は Unity に依存しない
    /// <see cref="CameraTransition"/> に任せ、このクラスは結果をカメラの Transform に反映するだけにする。
    /// 切り替えている間だけコルーチンで動かし、止まっているときは毎フレームの処理をしない (docs/decisions/0012)。
    /// </para>
    /// <para>このコンポーネントはカメラのオブジェクトに付ける。編集中は動かない ([ExecuteAlways] にしない)。</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraRig : MonoBehaviour
    {
        /// <summary>斜め見下ろしのときのカメラの位置。Prefab (Assets/Prefabs/Camera/MainCamera.prefab) には、盤の大きさから求めた値が保存されている。</summary>
        [SerializeField]
        private Vector3 obliquePosition = new Vector3(4.375f, 7f, -5.63f);

        /// <summary>斜め見下ろしのときの、下を向く角度 (度)。</summary>
        [SerializeField]
        private float obliquePitch = CameraViewSet.ObliquePitch;

        /// <summary>斜め見下ろしのときの、水平に回す角度 (度)。0 で +Z 方向 (1P)、180 で反対側から見る (2P、Issue #145)。</summary>
        [SerializeField]
        private float obliqueYaw;

        /// <summary>真上のときのカメラの位置。この既定値もセットアップが上書きする。</summary>
        [SerializeField]
        private Vector3 topDownPosition = new Vector3(4.375f, 16f, 4.375f);

        /// <summary>真上のときの、下を向く角度 (度)。</summary>
        [SerializeField]
        private float topDownPitch = 90f;

        /// <summary>真上のときの、水平に回す角度 (度)。2P のカメラでは 180 になり、画面の上が 2P から見て奥になる。</summary>
        [SerializeField]
        private float topDownYaw;

        /// <summary>切り替えにかける秒数。</summary>
        [SerializeField]
        [Min(0f)]
        private float transitionSeconds = 0.6f;

        /// <summary>今の視点の種類 (切り替えの途中なら、向かっている先)。</summary>
        private CameraViewKind currentView = CameraViewKind.Oblique;

        /// <summary>
        /// 最後に Transform へ反映した視点。切り替えの始点に使う。
        /// Transform.eulerAngles から作り直すと、Yaw の 0/360 度の誤差や、真上 (Pitch 90) 付近の表し方の揺れで始点がずれるため。
        /// </summary>
        private CameraPose lastPose;

        /// <summary><see cref="lastPose"/> に値が入っているか (まだ一度も反映していなければ false)。</summary>
        private bool hasLastPose;

        /// <summary>動いている切り替えのコルーチン。止まっているときは null。</summary>
        private Coroutine running;

        /// <summary>今の視点の種類 (切り替えの途中なら、向かっている先)。</summary>
        public CameraViewKind CurrentView => currentView;

        /// <summary>切り替えの最中か。</summary>
        public bool IsTransitioning => running != null;

        /// <summary>
        /// 2つの視点の位置と向きを設定する。Editor のセットアップが、盤の大きさから求めた値 (<see cref="CameraViewSet"/>) を入れるのに使う。
        /// </summary>
        /// <param name="views">視点の組。</param>
        public void Configure(CameraViewSet views)
        {
            CameraPose oblique = views.Get(CameraViewKind.Oblique);
            CameraPose topDown = views.Get(CameraViewKind.TopDown);
            obliquePosition = new Vector3(oblique.X, oblique.Y, oblique.Z);
            obliquePitch = oblique.Pitch;
            obliqueYaw = oblique.Yaw;
            topDownPosition = new Vector3(topDown.X, topDown.Y, topDown.Z);
            topDownPitch = topDown.Pitch;
            topDownYaw = topDown.Yaw;
        }

        /// <summary>視点を滑らかに切り替える。切り替えの途中なら、今の位置から新しい先へ向かう。</summary>
        /// <param name="view">切り替える先。</param>
        public void SetView(CameraViewKind view)
        {
            // すでにその視点で静止している (または向かっている) ときは何もしない
            if (currentView == view && (running != null || hasLastPose)) return;

            if (running != null) StopCoroutine(running);
            running = null;
            currentView = view;

            CameraPose target = GetPose(view);
            // 編集中 (Play していない) はコルーチンが進まないので、すぐ切り替える (Editor のプレビュー用)
            if (transitionSeconds <= 0f || !isActiveAndEnabled || !Application.isPlaying)
            {
                Apply(target);
                return;
            }
            running = StartCoroutine(Transition(CurrentPose(), target));
        }

        /// <summary>視点を補間せずにすぐ切り替える (シーンの初期状態や撮影用)。</summary>
        /// <param name="view">切り替える先。</param>
        public void SnapTo(CameraViewKind view)
        {
            if (running != null) StopCoroutine(running);
            running = null;
            currentView = view;
            Apply(GetPose(view));
        }

        /// <summary>無効になったとき、コルーチンは Unity が止めるので、実行中の印だけ消す。</summary>
        private void OnDisable()
        {
            running = null;
        }

        /// <summary>切り替えの間だけ毎フレーム位置と向きを更新し、終わったら終了する。</summary>
        /// <param name="from">始まりの視点。</param>
        /// <param name="to">終わりの視点。</param>
        private IEnumerator Transition(CameraPose from, CameraPose to)
        {
            float elapsed = 0f;
            while (!CameraTransition.IsFinished(elapsed, transitionSeconds))
            {
                Apply(CameraTransition.Evaluate(from, to, elapsed, transitionSeconds));
                yield return null;
                // 時間の進みを止める演出 (ポーズなど、Time.timeScale = 0) でも、視点の切り替えは進めたいので unscaled を使う
                elapsed += Time.unscaledDeltaTime;
            }
            Apply(to);
            running = null;
        }

        /// <summary>視点の種類に対応する位置と向きを返す。</summary>
        /// <param name="view">視点の種類。</param>
        /// <returns>位置と向き。</returns>
        private CameraPose GetPose(CameraViewKind view)
        {
            return view == CameraViewKind.TopDown
                ? new CameraPose(topDownPosition.x, topDownPosition.y, topDownPosition.z, topDownPitch, topDownYaw)
                : new CameraPose(obliquePosition.x, obliquePosition.y, obliquePosition.z, obliquePitch, obliqueYaw);
        }

        /// <summary>切り替えの始点にする、今の視点を返す。一度も反映していなければ Transform から作る。</summary>
        /// <returns>今の位置と向き。</returns>
        private CameraPose CurrentPose()
        {
            if (hasLastPose) return lastPose;
            Vector3 position = transform.position;
            Vector3 euler = transform.eulerAngles;
            return new CameraPose(position.x, position.y, position.z, euler.x, euler.y);
        }

        /// <summary>視点をカメラの Transform に反映する。</summary>
        /// <param name="pose">反映する視点。</param>
        private void Apply(CameraPose pose)
        {
            lastPose = pose;
            hasLastPose = true;
            transform.SetPositionAndRotation(
                new Vector3(pose.X, pose.Y, pose.Z),
                Quaternion.Euler(pose.Pitch, pose.Yaw, 0f));
        }
    }
}
