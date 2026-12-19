using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Chess.Editor.Review
{
    /// <summary>
    /// レビュー用のスクリーンショットを撮る。Tools/capture.sh から使う。
    /// <para>
    /// エディタが開いているときは、依頼ファイル (Temp/ReviewCapture/request.json) を監視して撮影する。
    /// エディタが閉じているときは、batchmode から <see cref="CaptureFromCommandLine"/> が呼ばれる。
    /// どちらも同じ <see cref="Execute"/> で撮影し、結果を response.json に書く。
    /// </para>
    /// </summary>
    [InitializeOnLoad]
    public static class ReviewCapture
    {
        /// <summary>Tools/capture.sh が撮影の依頼を書くファイル (プロジェクトルートからの相対パス)。</summary>
        private const string RequestPath = "Temp/ReviewCapture/request.json";

        /// <summary>撮影の結果を書くファイル。Tools/capture.sh がこれを待つ。</summary>
        private const string ResponsePath = "Temp/ReviewCapture/response.json";

        /// <summary>依頼ファイルを確認する間隔 (秒)。毎フレーム確認するとエディタが重くなるため間引く。</summary>
        private const double PollIntervalSeconds = 1.0;

        /// <summary>
        /// 撮影前に空回しするフレーム数。
        /// HDRP の自動露出や TAA は前のフレームの結果を使うため、1回目の描画は暗すぎたり明るすぎたりする。
        /// </summary>
        private const int WarmupFrames = 8;

        /// <summary>次に依頼ファイルを確認する時刻 (EditorApplication.timeSinceStartup 基準)。</summary>
        private static double nextPollTime;

        /// <summary>
        /// エディタの起動時とスクリプトの再読み込み時に呼ばれ、依頼ファイルの監視を始める。
        /// batchmode では <see cref="CaptureFromCommandLine"/> が直接呼ばれるので監視しない。
        /// </summary>
        static ReviewCapture()
        {
            if (!Application.isBatchMode)
            {
                EditorApplication.update += PollRequest;
            }
        }

        /// <summary>
        /// エディタが開いているときの入口。依頼ファイルがあれば撮影し、結果を書く。
        /// </summary>
        private static void PollRequest()
        {
            if (EditorApplication.timeSinceStartup < nextPollTime) return;
            nextPollTime = EditorApplication.timeSinceStartup + PollIntervalSeconds;

            if (!File.Exists(RequestPath)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            // エージェントがディスク上で変更したシーンやスクリプトを取り込む。
            // スクリプトが変わっていた場合はここでコンパイルが始まり、終わるとドメインが再読み込みされる。
            // 古いコードで撮らないよう、依頼ファイルは消さずに残し、再読み込み後の確認に回す。
            AssetDatabase.Refresh();
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            string json = File.ReadAllText(RequestPath);
            File.Delete(RequestPath);

            CaptureResponse response = Execute(ParseRequest(json), restoreOpenScenes: true);
            WriteResponse(response, ResponsePath);
        }

        /// <summary>
        /// batchmode での入口。<c>-reviewRequest &lt;path&gt;</c> で渡された依頼を撮影し、
        /// 結果を <c>-reviewResponse &lt;path&gt;</c> に書いて、終了コードでも結果を返す。
        /// </summary>
        /// <remarks>
        /// Unity は起動時と終了時にプロジェクトの Temp/ を消すため、batchmode では依頼と結果のファイルを
        /// プロジェクトの外 (Tools/capture.sh が用意する OS の一時フォルダ) でやり取りする。
        /// </remarks>
        public static void CaptureFromCommandLine()
        {
            string requestPath = GetCommandLineValue("-reviewRequest") ?? RequestPath;
            string responsePath = GetCommandLineValue("-reviewResponse") ?? ResponsePath;
            CaptureResponse response = Execute(ParseRequest(File.ReadAllText(requestPath)), restoreOpenScenes: false);
            WriteResponse(response, responsePath);
            EditorApplication.Exit(response.ok ? 0 : 1);
        }

        /// <summary>
        /// 依頼されたシーンを順に撮影する。例外は投げず、失敗は <see cref="CaptureResponse.error"/> に入れて返す。
        /// </summary>
        /// <remarks>
        /// 既にエディタで開いているシーンは、開き直さずに今の状態 (未保存の変更を含む) のまま撮る。
        /// 開いていないシーンだけを開いて撮り、最後に元のシーン構成に戻す。
        /// 開いていないシーンを開くと未保存の変更が消えるため、そのときだけ未保存の変更があれば撮影をやめる。
        /// (docs/decisions/0001)
        /// </remarks>
        /// <param name="request">撮影の依頼。</param>
        /// <param name="restoreOpenScenes">
        /// true なら撮影前に開いていたシーンを最後に開き直す (エディタを使っている人の作業を崩さないため)。
        /// </param>
        private static CaptureResponse Execute(CaptureRequest request, bool restoreOpenScenes)
        {
            var response = new CaptureResponse { id = request.id };
            SceneSetup[] originalSetup = null;

            try
            {
                Directory.CreateDirectory(request.outDir);
                var files = new string[request.scenes.Length];

                // 1. 既に開いているシーンを、開き直さずに撮る。シーン構成を変える前に撮らないと、今の状態が失われる。
                var notLoaded = new List<int>();
                for (int i = 0; i < request.scenes.Length; i++)
                {
                    Scene loaded = SceneManager.GetSceneByPath(request.scenes[i]);
                    if (loaded.IsValid() && loaded.isLoaded)
                    {
                        files[i] = CaptureLoadedScene(loaded, request);
                    }
                    else
                    {
                        notLoaded.Add(i);
                    }
                }

                // 2. 開いていないシーンを開いて撮る。
                if (notLoaded.Count > 0)
                {
                    if (restoreOpenScenes)
                    {
                        // 別のシーンを開くと、今開いているシーンの未保存の変更が消える。勝手に保存もしないので、撮影をやめる。
                        string dirtyScene = FindDirtySceneName();
                        if (dirtyScene != null)
                        {
                            throw new InvalidOperationException(
                                $"シーン '{dirtyScene}' に未保存の変更があるため、別のシーンを開いて撮影できませんでした。保存してから再実行してください。");
                        }

                        originalSetup = EditorSceneManager.GetSceneManagerSetup();
                    }

                    foreach (int i in notLoaded)
                    {
                        files[i] = OpenAndCaptureScene(request.scenes[i], request);
                    }
                }

                response.files = files;
                response.ok = true;
            }
            catch (Exception e)
            {
                response.ok = false;
                response.error = e.Message;
                Debug.LogException(e);
            }
            finally
            {
                if (originalSetup != null)
                {
                    RestoreScenes(originalSetup);
                }
            }

            return response;
        }

        /// <summary>
        /// シーンファイルを開いて (それまでのシーンは閉じる) 撮影する。
        /// </summary>
        /// <returns>保存した PNG のパス (プロジェクトルートからの相対パス)。</returns>
        private static string OpenAndCaptureScene(string scenePath, CaptureRequest request)
        {
            if (!File.Exists(scenePath))
            {
                throw new FileNotFoundException($"シーンが見つかりません: {scenePath}");
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            return CaptureLoadedScene(scene, request);
        }

        /// <summary>
        /// 読み込み済みのシーンを、そのシーンにあるカメラで描画して PNG に保存する。シーンの状態は変えない。
        /// </summary>
        /// <returns>保存した PNG のパス (プロジェクトルートからの相対パス)。</returns>
        private static string CaptureLoadedScene(Scene scene, CaptureRequest request)
        {
            Camera camera = FindCamera(scene, request.camera);
            if (camera == null)
            {
                throw new InvalidOperationException($"{scene.path} に撮影に使えるカメラがありません。");
            }

            byte[] png = RenderToPng(camera, request.width, request.height);
            string outPath = Path.Combine(request.outDir, Path.GetFileNameWithoutExtension(scene.path) + ".png")
                .Replace('\\', '/');
            File.WriteAllBytes(outPath, png);
            return outPath;
        }

        /// <summary>
        /// カメラを一時的な RenderTexture に描画し、PNG のバイト列にする。カメラの設定は元に戻す。
        /// </summary>
        /// <remarks>
        /// Screen Space - Overlay の Canvas はカメラの描画に含まれないため写らない。
        /// UI をレビューで写したい場合は Screen Space - Camera にする (docs/architecture.md)。
        /// </remarks>
        private static byte[] RenderToPng(Camera camera, int width, int height)
        {
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            Texture2D texture = null;

            try
            {
                camera.targetTexture = renderTexture;
                for (int i = 0; i < WarmupFrames; i++)
                {
                    camera.Render();
                }

                // GPU 上の描画結果を CPU 側のテクスチャへ読み戻す。ReadPixels は RenderTexture.active から読む。
                RenderTexture.active = renderTexture;
                texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                return texture.EncodeToPNG();
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                renderTexture.Release();
                Object.DestroyImmediate(renderTexture);
                if (texture != null) Object.DestroyImmediate(texture);
            }
        }

        /// <summary>
        /// 撮影に使うカメラを <paramref name="scene"/> の中から探す。
        /// 名前の指定があればその GameObject のカメラ、なければ MainCamera タグのカメラ、それもなければ最初に見つかったカメラ。
        /// </summary>
        /// <remarks>複数のシーンを開いているとき、別のシーンのカメラで撮らないよう、シーンで絞り込む。</remarks>
        private static Camera FindCamera(Scene scene, string cameraName)
        {
            Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(c => c.gameObject.scene == scene)
                .ToArray();
            if (!string.IsNullOrEmpty(cameraName))
            {
                return cameras.FirstOrDefault(c => c.gameObject.name == cameraName);
            }

            return cameras.FirstOrDefault(c => c.CompareTag("MainCamera")) ?? cameras.FirstOrDefault();
        }

        /// <summary>開いているシーンのうち、未保存の変更があるものの名前を返す。なければ null。</summary>
        private static string FindDirtySceneName()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty) return string.IsNullOrEmpty(scene.name) ? "Untitled" : scene.name;
            }

            return null;
        }

        /// <summary>
        /// 撮影前に開いていたシーンを開き直す。保存されたことのないシーン (Untitled) はパスがなく開き直せないため、
        /// それしか開いていなかった場合は空のシーンを作る。
        /// </summary>
        private static void RestoreScenes(SceneSetup[] setup)
        {
            SceneSetup[] restorable = setup.Where(s => !string.IsNullOrEmpty(s.path)).ToArray();
            if (restorable.Length > 0)
            {
                EditorSceneManager.RestoreSceneManagerSetup(restorable);
            }
            else
            {
                EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            }
        }

        /// <summary>依頼の JSON を読み、足りない値を既定値で補う。</summary>
        private static CaptureRequest ParseRequest(string json)
        {
            CaptureRequest request = JsonUtility.FromJson<CaptureRequest>(json);
            if (request.scenes == null || request.scenes.Length == 0)
            {
                throw new ArgumentException("撮影するシーンが指定されていません。");
            }

            if (request.width <= 0) request.width = CaptureRequest.DefaultWidth;
            if (request.height <= 0) request.height = CaptureRequest.DefaultHeight;
            if (string.IsNullOrEmpty(request.outDir)) request.outDir = "ReviewShots";
            return request;
        }

        /// <summary>
        /// 結果を <paramref name="path"/> に書く。書きかけのファイルを読まれないよう、一時ファイルに書いてから置き換える。
        /// </summary>
        private static void WriteResponse(CaptureResponse response, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, JsonUtility.ToJson(response, true));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tempPath, path);
        }

        /// <summary>コマンドライン引数から <paramref name="name"/> の次の値を取り出す。なければ null。</summary>
        private static string GetCommandLineValue(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        /// <summary>Tools/capture.sh から渡される撮影の依頼。JsonUtility で読むため public フィールドにしている。</summary>
        [Serializable]
        private class CaptureRequest
        {
            /// <summary>依頼の幅の既定値 (px)。</summary>
            public const int DefaultWidth = 1280;

            /// <summary>依頼の高さの既定値 (px)。</summary>
            public const int DefaultHeight = 720;

            /// <summary>依頼の識別子。結果と依頼の対応をとるために使う。</summary>
            public string id;

            /// <summary>撮影するシーンのパス (例: Assets/OutdoorsScene.unity)。</summary>
            public string[] scenes;

            /// <summary>画像の幅 (px)。</summary>
            public int width = DefaultWidth;

            /// <summary>画像の高さ (px)。</summary>
            public int height = DefaultHeight;

            /// <summary>画像の保存先 (プロジェクトルートからの相対パス)。</summary>
            public string outDir = "ReviewShots";

            /// <summary>撮影に使うカメラの GameObject 名。空なら MainCamera。</summary>
            public string camera;
        }

        /// <summary>撮影の結果。Tools/capture.sh が読む。</summary>
        [Serializable]
        private class CaptureResponse
        {
            /// <summary>対応する依頼の識別子。</summary>
            public string id;

            /// <summary>すべてのシーンを撮影できたか。</summary>
            public bool ok;

            /// <summary>保存した PNG のパス。</summary>
            public string[] files;

            /// <summary>失敗したときの理由。</summary>
            public string error;
        }
    }
}
