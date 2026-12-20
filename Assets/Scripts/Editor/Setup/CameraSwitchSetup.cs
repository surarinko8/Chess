using System.IO;
using Chess.Core.Config;
using Chess.Presentation.Board;
using Chess.Presentation.Layout;
using Chess.Presentation.Match;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Chess.Editor.Setup
{
    /// <summary>
    /// Issue #41 (視点の切り替え) に必要なシーンの部品を作る。CLAUDE.md の「シーンは手で書き換えない」に従い、このスクリプトで作る。
    /// 盤のシーンのカメラに <see cref="CameraRig"/> を付けて盤の大きさに合う視点を入れ、試合の持ち主 (<see cref="MatchSession"/>) につなぐ。
    /// 撮影用の複製シーンは、盤のシーンを複製し直して同じカメラにそろえる。
    /// 何度実行しても同じ結果になる。MoveSelectSetup.Run の後に実行する (撮影用シーンの複製元が盤のシーンのため)。
    /// batchmode の例: <c>Unity.exe -batchmode -projectPath . -executeMethod Chess.Editor.Setup.CameraSwitchSetup.Run -quit</c>
    /// </summary>
    public static class CameraSwitchSetup
    {
        /// <summary>盤のシーン。</summary>
        private const string BoardScenePath = "Assets/Scenes/Board.unity";

        /// <summary>
        /// 斜め見下ろしを撮影するためのシーン。Board.unity の複製。
        /// Board.unity は移動モード (真上) を見せるので、普段の視点を撮るために何も選ばない状態を見せる。
        /// 見せる状態は、シーンのパスから Editor のプレビュー (MatchScenePreview) が決める。
        /// </summary>
        private const string ObliqueScenePath = "Assets/Scenes/Review/BoardOblique.unity";

        /// <summary>カメラの部品を作り、撮影用のシーンを盤のシーンから複製し直す。</summary>
        [MenuItem("Chess/Setup/Issue 41 視点切り替えの部品を作る")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(BoardScenePath, OpenSceneMode.Single);
            Camera camera = Camera.main;
            var rig = camera.GetComponent<CameraRig>();
            if (rig == null) rig = camera.gameObject.AddComponent<CameraRig>();

            GameConfig config = GameConfig.Standard;
            rig.Configure(CameraViewSet.ForBoard(BoardLayout.Standard, config.BoardWidth, config.BoardHeight));
            rig.SnapTo(CameraViewKind.Oblique);
            EditorUtility.SetDirty(rig);

            // 試合の持ち主に、視点を切り替えるカメラをつなぐ
            var session = Object.FindFirstObjectByType<MatchSession>();
            var serialized = new SerializedObject(session);
            serialized.FindProperty("cameraRig").objectReferenceValue = rig;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            CopyBoardScene(MoveSelectSetup.CostScenePath);
            CopyBoardScene(ObliqueScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(BoardScenePath, OpenSceneMode.Single);
        }

        /// <summary>盤のシーンを、別のパスに複製する (あれば中身だけを上書きする)。</summary>
        /// <param name="path">複製先のパス。</param>
        private static void CopyBoardScene(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (File.Exists(path))
            {
                // 消してから複製し直すと GUID が変わる (.meta の差分が出る) ので、中身だけを上書きする
                File.Copy(BoardScenePath, path, true);
                AssetDatabase.ImportAsset(path);
            }
            else
            {
                AssetDatabase.CopyAsset(BoardScenePath, path);
            }
        }
    }
}
