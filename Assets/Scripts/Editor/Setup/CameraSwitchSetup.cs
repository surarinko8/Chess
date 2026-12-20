using System.IO;
using Chess.Presentation.Board;
using Chess.Presentation.Layout;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Chess.Editor.Setup
{
    /// <summary>
    /// Issue #41 (視点の切り替え) に必要なシーンの部品を作る。CLAUDE.md の「シーンは手で書き換えない」に従い、このスクリプトで作る。
    /// 盤のシーンのカメラに <see cref="CameraRig"/> を付けて盤の大きさに合う視点を入れ、真上の視点を撮影するための複製シーンを作る。
    /// 何度実行しても同じ結果になる。
    /// batchmode の例: <c>Unity.exe -batchmode -projectPath . -executeMethod Chess.Editor.Setup.CameraSwitchSetup.Run -quit</c>
    /// </summary>
    public static class CameraSwitchSetup
    {
        /// <summary>盤のシーン。</summary>
        private const string BoardScenePath = "Assets/Scenes/Board.unity";

        /// <summary>
        /// 真上の視点を撮影するためのシーン。Board.unity の複製で、カメラだけを真上に置いて保存する。
        /// 移動モードを見せる状態は、シーンのパスから Editor のプレビュー (MatchScenePreview) が決める。
        /// </summary>
        private const string TopDownScenePath = "Assets/Scenes/Review/BoardTopDown.unity";

        /// <summary>カメラの部品を作り、真上の撮影用シーンを作る。</summary>
        [MenuItem("Chess/Setup/Issue 41 視点切り替えの部品を作る")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(BoardScenePath, OpenSceneMode.Single);
            Camera camera = Camera.main;
            var rig = camera.GetComponent<CameraRig>();
            if (rig == null) rig = camera.gameObject.AddComponent<CameraRig>();

            Chess.Core.Config.GameConfig config = Chess.Core.Config.GameConfig.Standard;
            rig.Configure(CameraViewSet.ForBoard(BoardLayout.Standard, config.BoardWidth, config.BoardHeight));
            rig.SnapTo(CameraViewKind.Oblique);
            EditorUtility.SetDirty(rig);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            CreateTopDownScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>盤のシーンを複製し、カメラを真上にして保存する。</summary>
        private static void CreateTopDownScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TopDownScenePath));
            if (File.Exists(TopDownScenePath))
            {
                // 消してから複製し直すと GUID が変わる (.meta の差分が出る) ので、中身だけを上書きする
                File.Copy(BoardScenePath, TopDownScenePath, true);
                AssetDatabase.ImportAsset(TopDownScenePath);
            }
            else
            {
                AssetDatabase.CopyAsset(BoardScenePath, TopDownScenePath);
            }

            var scene = EditorSceneManager.OpenScene(TopDownScenePath, OpenSceneMode.Single);
            Camera.main.GetComponent<CameraRig>().SnapTo(CameraViewKind.TopDown);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.OpenScene(BoardScenePath, OpenSceneMode.Single);
        }
    }
}
