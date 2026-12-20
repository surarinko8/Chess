using System.IO;
using Chess.Core.Config;
using Chess.Presentation.Board;
using Chess.Presentation.Match;
using Chess.Presentation.Ui;
using TMPro;
using UnityEditor;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Chess.Editor.Setup
{
    /// <summary>
    /// Issue #25 (マスを選んで駒を移動する操作) に必要なアセットとシーンの部品を作る。
    /// CLAUDE.md の「シーンは手で書き換えない」に従い、シーンとマテリアルとフォントはこのスクリプトで作る。
    /// 何度実行しても同じ結果になる (既にあるものは作り直さず、設定だけそろえる)。
    /// <para>
    /// 手順: (1) <see cref="ImportTextMeshProResources"/> で TextMeshPro の必須リソースを取り込む (取り込みは非同期なので別の実行にする)。
    /// (2) <see cref="Run"/> でフォント・マテリアル・シーンの部品を作る。
    /// batchmode の例: <c>Unity.exe -batchmode -projectPath . -executeMethod Chess.Editor.Setup.MoveSelectSetup.Run -quit</c>
    /// </para>
    /// </summary>
    public static class MoveSelectSetup
    {
        /// <summary>盤のシーン。</summary>
        private const string BoardScenePath = "Assets/Scenes/Board.unity";

        /// <summary>
        /// コスト不足の表示を撮影するためのシーン。Board.unity の複製。
        /// 見せる状態 (コスト不足) は、シーンのパスから Editor のプレビュー (Assets/Scripts/Editor/Preview/MatchScenePreview.cs) が決める。
        /// </summary>
        internal const string CostScenePath = "Assets/Scenes/Review/BoardInsufficientCost.unity";

        /// <summary>日本語の文字を含むフォントの元 (docs/decisions/0011)。</summary>
        private const string FontSourcePath = "Assets/Fonts/NotoSansJP-Regular-Subset.ttf";

        /// <summary>TextMeshPro 用に作るフォントアセット。</summary>
        private const string FontAssetPath = "Assets/Fonts/NotoSansJP-Regular-Subset SDF.asset";

        /// <summary>強調表示のマテリアルを置くフォルダ。</summary>
        private const string MaterialFolder = "Assets/Materials/Highlight";

        /// <summary>強調表示の板の Prefab (docs/decisions/0013)。</summary>
        private const string HighlightPrefabPath = "Assets/Prefabs/Board/SquareHighlight.prefab";

        /// <summary>
        /// 移動できるマスの板の色。Okabe-Ito の Sky Blue (#56B4E9) を半透明にしたもの。
        /// 出典: Okabe &amp; Ito, "Color Universal Design (CUD)"。赤と緑の区別に頼らない (docs/decisions/0011)。
        /// </summary>
        private static readonly Color MovableColor = new Color32(0x56, 0xB4, 0xE9, 0x99);

        /// <summary>選んでいる駒のマスの板の色。Okabe-Ito の Blue (#0072B2) を半透明にしたもの。</summary>
        private static readonly Color SelectedColor = new Color32(0x00, 0x72, 0xB2, 0xB3);

        /// <summary>TextMeshPro の必須リソース (設定・標準のフォント・シェーダー) を取り込む。取り込みは非同期なので、終わるまで待ってから Unity を終了する。<see cref="Run"/> は別の実行で行う。</summary>
        public static void ImportTextMeshProResources()
        {
            // TMP_PackageResourceImporter.ImportResources は、uGUI が Packages にない (PackageCache にある) 場合にパッケージを見つけられないので、
            // パッケージマネージャーから場所を引いて、直接取り込む。取り込みの完了を待って終了する (-quit だと取り込み前に終わる)。
            string packagePath = UnityEditor.PackageManager.PackageInfo.FindForPackageName("com.unity.ugui").resolvedPath;
            AssetDatabase.importPackageCompleted += _ => EditorApplication.Exit(0);
            AssetDatabase.ImportPackage(packagePath + "/Package Resources/TMP Essential Resources.unitypackage", false);
        }

        /// <summary>フォント・マテリアル・シーンの部品を作り、シーンを保存する。</summary>
        [MenuItem("Chess/Setup/Issue 25 マス選択の部品を作る")]
        public static void Run()
        {
            TMP_FontAsset font = EnsureFontAsset();
            Material movable = EnsureHighlightMaterial("MovableSquare", MovableColor);
            Material selected = EnsureHighlightMaterial("SelectedSquare", SelectedColor);
            MeshRenderer panel = EnsureHighlightPrefab(movable);

            SetUpBoardScene(font, movable, selected, panel);
            CreateCostScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>
        /// 日本語を含む TextMeshPro のフォントアセットを作る。
        /// 動的に文字を追加する形 (Dynamic) にして、新しい文字を使っても作り直さなくて済むようにし、
        /// 今使う文字だけは先に入れておく (編集中の撮影で、初回の描画に文字が間に合わないのを防ぐ)。
        /// </summary>
        /// <returns>フォントアセット。</returns>
        private static TMP_FontAsset EnsureFontAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null) return existing;

            var source = AssetDatabase.LoadAssetAtPath<Font>(FontSourcePath);
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(
                source, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            asset.name = Path.GetFileNameWithoutExtension(FontAssetPath);
            AssetDatabase.CreateAsset(asset, FontAssetPath);

            // アトラスとマテリアルはサブアセットとして保存しないと、再読み込みで失われる
            asset.atlasTextures[0].name = asset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);

            asset.TryAddCharacters("コストが不足していて、移動できません この駒は動けるマスがありません");
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>
        /// 半透明の板のマテリアル (HDRP/Unlit の Transparent) を作る。
        /// HDRP のマテリアルは、透明にするために複数のプロパティとキーワードを合わせる必要があるので、最後に HDRP 自身の検証を通す。
        /// </summary>
        /// <param name="name">マテリアルの名前。</param>
        /// <param name="color">板の色 (アルファは透け具合)。</param>
        /// <returns>マテリアル。</returns>
        private static Material EnsureHighlightMaterial(string name, Color color)
        {
            Directory.CreateDirectory(MaterialFolder);
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("HDRP/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_UnlitColor", color);
            material.SetFloat("_SurfaceType", 1f);          // Transparent
            material.SetFloat("_BlendMode", 0f);            // Alpha
            material.SetFloat("_ZWrite", 0f);               // 透明は深度に書かない (後ろの駒を隠さない)
            material.SetFloat("_AlphaCutoffEnable", 0f);
            material.SetFloat("_DoubleSidedEnable", 0f);
            material.SetFloat("_EnableFogOnTransparent", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            HDMaterial.SetSurfaceType(material, true);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// 強調表示の板の Prefab を作る (docs/decisions/0013)。上を向いた Quad で、Collider は付けない (盤のクリックを板が奪わないため)。
        /// 影を落とさず受けない (薄い板の影は見た目のノイズになる)。位置と大きさは SquareHighlightView が盤の取り決めから決める。
        /// 毎回作り直して上書きする (同じパスへの保存なので、GUID は変わらず、参照は切れない)。
        /// </summary>
        /// <param name="material">板の既定のマテリアル (移動先)。表示のときに SquareHighlightView が差し替える。</param>
        /// <returns>Prefab の MeshRenderer。</returns>
        private static MeshRenderer EnsureHighlightPrefab(Material material)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(HighlightPrefabPath));
            var panel = new GameObject("SquareHighlight", typeof(MeshFilter), typeof(MeshRenderer));
            try
            {
                // 組み込みの Quad は -Z を向いているので、X 軸まわりに 90 度回して上 (+Y) に向ける
                panel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                panel.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                var meshRenderer = panel.GetComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = material;
                meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                meshRenderer.receiveShadows = false;
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(panel, HighlightPrefabPath);
                return prefab.GetComponent<MeshRenderer>();
            }
            finally
            {
                Object.DestroyImmediate(panel);
            }
        }

        /// <summary>
        /// 盤のシーンに、入力 (EventSystem・Physics Raycaster・盤の Collider)・強調表示・メッセージ・試合の状態を置く。
        /// </summary>
        /// <param name="font">メッセージのフォント。</param>
        /// <param name="movable">移動先の板のマテリアル。</param>
        /// <param name="selected">選択中の板のマテリアル。</param>
        /// <param name="panel">強調表示の板の Prefab。</param>
        private static void SetUpBoardScene(TMP_FontAsset font, Material movable, Material selected, MeshRenderer panel)
        {
            var scene = EditorSceneManager.OpenScene(BoardScenePath, OpenSceneMode.Single);

            var boardView = Object.FindFirstObjectByType<BoardView>();
            Camera camera = Camera.main;

            if (camera.GetComponent<PhysicsRaycaster>() == null) camera.gameObject.AddComponent<PhysicsRaycaster>();

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            BoardInput boardInput = EnsureBoardInput(boardView);
            SquareHighlightView highlight = EnsureChild<SquareHighlightView>(boardView.transform, "Highlight");
            SetReferences(highlight, ("panelPrefab", panel), ("movableMaterial", movable), ("selectedMaterial", selected));

            var matchObject = EnsureRoot("Match");
            var session = EnsureComponent<MatchSession>(matchObject);
            MessageView message = EnsureMessageUi(matchObject.transform, camera, font);
            SetReferences(session,
                ("boardView", boardView), ("boardInput", boardInput), ("highlightView", highlight), ("messageView", message));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// 盤を覆う Collider を持つ入力を作る。Collider は盤の周りに1マスずつ余白を足した薄い箱で、上面が盤の上面 (Y=0) に合う。
        /// 余白を足すのは、盤の周りのクリックを「選択の取り消し」として受けるため。
        /// </summary>
        /// <param name="boardView">盤の表示。この子に作る。</param>
        /// <returns>入力。</returns>
        private static BoardInput EnsureBoardInput(BoardView boardView)
        {
            Transform child = boardView.transform.Find("BoardInput");
            GameObject obj = child != null ? child.gameObject : new GameObject("BoardInput", typeof(BoxCollider));
            obj.transform.SetParent(boardView.transform, false);
            obj.transform.localPosition = Vector3.zero;

            GameConfig config = GameConfig.Standard;
            float size = Chess.Presentation.Layout.BoardLayout.Standard.SquareSize;
            const float thickness = 0.1f;
            var box = obj.GetComponent<BoxCollider>();
            // 盤の中心は ((幅-1)/2, (高さ-1)/2) マス。上面を Y=0 に合わせるので、中心の高さは厚みの半分だけ下げる
            box.center = new Vector3((config.BoardWidth - 1) / 2f * size, -thickness / 2f, (config.BoardHeight - 1) / 2f * size);
            box.size = new Vector3((config.BoardWidth + 2) * size, thickness, (config.BoardHeight + 2) * size);

            var input = EnsureComponent<BoardInput>(obj);
            SetReferences(input, ("boardRoot", boardView.transform));
            return input;
        }

        /// <summary>
        /// メッセージの UI (Screen Space - Camera の Canvas、暗い帯、TextMeshPro の文字) をシーンに置く (docs/decisions/0013)。
        /// Canvas は無効にして保存し、MessageView が出すときだけ有効にする。文字は空にしておく。
        /// 前の作り方 (MessageView が実行時に Canvas を組み立てていたとき) の、Canvas を持たない "Message" があれば作り直す。
        /// </summary>
        /// <param name="parent">置く先 (試合の持ち主)。</param>
        /// <param name="camera">Canvas を映すカメラ。</param>
        /// <param name="font">日本語を含むフォント。</param>
        /// <returns>メッセージの表示。</returns>
        private static MessageView EnsureMessageUi(Transform parent, Camera camera, TMP_FontAsset font)
        {
            Transform existing = parent.Find("Message");
            if (existing != null && existing.GetComponent<Canvas>() == null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            int uiLayer = LayerMask.NameToLayer("UI");
            Canvas canvas = EnsureChild<Canvas>(parent, "Message");
            canvas.gameObject.layer = uiLayer;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            // 盤や駒より手前にして、隠れないようにする (カメラから 1 m)
            canvas.planeDistance = 1f;
            canvas.enabled = false;

            // 画面の大きさが変わっても、文字の大きさが同じ割合になるようにする (基準は 1920x1080)
            var scaler = EnsureComponent<CanvasScaler>(canvas.gameObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // 盤の上でも読めるよう、暗い半透明の帯を文字の下に敷く
            Image background = EnsureChild<Image>(canvas.transform, "Background");
            background.gameObject.layer = uiLayer;
            background.color = new Color(0f, 0f, 0f, 0.75f);
            // 画面のクリックを邪魔しない (盤のクリックは Physics Raycaster で受けているので、UI が奪わないようにする)
            background.raycastTarget = false;
            var backgroundRect = (RectTransform)background.transform;
            backgroundRect.anchorMin = backgroundRect.anchorMax = new Vector2(0.5f, 0.12f);
            backgroundRect.pivot = new Vector2(0.5f, 0.5f);
            backgroundRect.anchoredPosition = Vector2.zero;
            backgroundRect.sizeDelta = new Vector2(1000f, 120f);

            TextMeshProUGUI text = EnsureChild<TextMeshProUGUI>(background.transform, "Text");
            text.gameObject.layer = uiLayer;
            text.font = font;
            text.text = string.Empty;
            text.fontSize = 48f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            var textRect = (RectTransform)text.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;

            var message = EnsureComponent<MessageView>(canvas.gameObject);
            SetReferences(message, ("canvas", canvas), ("text", text));
            return message;
        }

        /// <summary>
        /// コスト不足の撮影用に、盤のシーンを複製する。見せる状態はシーンのパスで決まるので (MatchScenePreview)、中身は Board.unity と同じ。
        /// </summary>
        private static void CreateCostScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CostScenePath));
            if (File.Exists(CostScenePath))
            {
                // 消してから複製し直すと GUID が変わる (.meta の差分が出る) ので、中身だけを上書きする
                File.Copy(BoardScenePath, CostScenePath, true);
                AssetDatabase.ImportAsset(CostScenePath);
            }
            else
            {
                AssetDatabase.CopyAsset(BoardScenePath, CostScenePath);
            }
        }

        /// <summary>ルートに同名のオブジェクトがあればそれを、なければ作って返す。</summary>
        /// <param name="name">名前。</param>
        /// <returns>オブジェクト。</returns>
        private static GameObject EnsureRoot(string name)
        {
            GameObject existing = GameObject.Find(name);
            return existing != null ? existing : new GameObject(name);
        }

        /// <summary>親の子に、名前の合うオブジェクトとそのコンポーネントを用意する。</summary>
        /// <typeparam name="T">付けるコンポーネント。</typeparam>
        /// <param name="parent">親。</param>
        /// <param name="name">子の名前。</param>
        /// <returns>コンポーネント。</returns>
        private static T EnsureChild<T>(Transform parent, string name) where T : Component
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }
            return EnsureComponent<T>(child.gameObject);
        }

        /// <summary>コンポーネントがなければ付けて返す。</summary>
        /// <typeparam name="T">コンポーネントの型。</typeparam>
        /// <param name="obj">付ける先。</param>
        /// <returns>コンポーネント。</returns>
        private static T EnsureComponent<T>(GameObject obj) where T : Component
        {
            var component = obj.GetComponent<T>();
            return component != null ? component : obj.AddComponent<T>();
        }

        /// <summary>private な [SerializeField] の参照を、名前を指定して設定する。</summary>
        /// <param name="target">設定する先。</param>
        /// <param name="references">フィールド名と参照の組。</param>
        private static void SetReferences(Object target, params (string Name, Object Value)[] references)
        {
            var serialized = new SerializedObject(target);
            foreach (var (name, value) in references)
            {
                serialized.FindProperty(name).objectReferenceValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

    }
}
