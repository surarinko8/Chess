using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Config;
using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using UnityEngine;

namespace Chess.Presentation.Board
{
    /// <summary>
    /// Core の盤 (<see cref="GameBoard"/>) の駒を 3D で表示する (Issue #24)。
    /// 盤のモデル (Board.fbx) はこのオブジェクトの子としてシーンに置き、駒のモデルはここで生成して子に並べる。
    /// <para>
    /// docs/decisions/0010 により、Play していないときも表示するため [ExecuteAlways] にし、
    /// 試合の状態が渡されていなければサンプルの盤面 (<see cref="SampleBoard"/>) を表示する。
    /// 生成した駒はシーンに保存しない (HideFlags で保存から外す)。
    /// </para>
    /// <para>
    /// 位置と向きは <see cref="BoardLayout"/> (docs/decisions/0009 の座標の取り決め) で決める。
    /// 駒のモデルは PieceKind と同じ名前のものを使い (docs/decisions/0007)、持ち主で白と黒のマテリアルに差し替える (0010)。
    /// </para>
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class BoardView : MonoBehaviour
    {
        /// <summary>
        /// 生成した駒に付ける HideFlags。シーンにもビルドにも保存せず、インスペクターでも編集させない
        /// (作り直すたびに消えるので、手で動かしても意味がない)。
        /// HideFlags.DontSave は使わない。DontUnloadUnusedAsset が含まれ、シーンを閉じても残る (取り残される) ため。
        /// </summary>
        private const HideFlags GeneratedFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild | HideFlags.NotEditable;

        /// <summary>
        /// 駒のモデル (Assets/Models/Pieces の FBX)。PieceKind と同じ名前のモデルを使う (docs/decisions/0007)。
        /// </summary>
        [SerializeField]
        [Tooltip("駒のモデル。名前を PieceKind (Pawn, Knight, Bishop, Rook, Queen, King) と一致させる。")]
        private GameObject[] piecePrefabs = new GameObject[0];

        /// <summary>1P の駒に使うマテリアル (白)。</summary>
        [SerializeField]
        private Material player1Material;

        /// <summary>2P の駒に使うマテリアル (黒)。</summary>
        [SerializeField]
        private Material player2Material;

        /// <summary>表示する盤。<see cref="Show"/> で渡されるまでは null で、そのあいだはサンプルの盤面を表示する。</summary>
        private GameBoard board;

        /// <summary>
        /// 生成した駒のオブジェクト。Core の駒と参照で対応付ける (docs/decisions/0007)。
        /// シリアライズしないので、ドメインリロードで空に戻る。そのときの取り残しは <see cref="Clear"/> が子を調べて消す。
        /// </summary>
        private readonly Dictionary<Piece, GameObject> pieceObjects = new Dictionary<Piece, GameObject>();

#if UNITY_EDITOR
        /// <summary>
        /// OnValidate からの作り直しを予約済みか。続けて値が変わったときに何度も予約しないためのもの。
        /// 実行中だけの状態なので、シーンに保存しない。
        /// </summary>
        [System.NonSerialized]
        private bool rebuildScheduled;
#endif

        /// <summary>
        /// 盤の状態を表示する。今の表示は消して作り直す。
        /// </summary>
        /// <param name="gameBoard">表示する盤。</param>
        /// <exception cref="System.ArgumentNullException"><paramref name="gameBoard"/> が null のとき。</exception>
        public void Show(GameBoard gameBoard)
        {
            board = gameBoard ?? throw new System.ArgumentNullException(nameof(gameBoard));
            if (isActiveAndEnabled)
            {
                Rebuild();
            }
        }

        /// <summary>
        /// 有効になったときに駒を生成する。[ExecuteAlways] なので、シーンを開いたとき・ドメインリロードの後・Play の開始時に呼ばれる。
        /// </summary>
        private void OnEnable()
        {
            Rebuild();
        }

        /// <summary>
        /// 無効になったときに駒を消す。コンポーネントを無効にしたとき・シーンを閉じるとき・ドメインリロードの前・
        /// Play の開始と終了の前に呼ばれる。ここで消しておくと、次の OnEnable で作り直したときに重複しない。
        /// </summary>
        private void OnDisable()
        {
            // GameObject (または親) を非アクティブにしている最中は、子を消すと Unity がエラーにする
            // ("Cannot destroy GameObject while it is being activated or deactivated")。
            // そのときは子も一緒に非表示になるので消さずに残し、再びアクティブになったときの OnEnable で Clear が消す。
            if (!gameObject.activeInHierarchy) return;
            Clear();
        }

        /// <summary>
        /// 破棄されるときにも駒を消す。非アクティブの GameObject からコンポーネントを外したときは、
        /// OnDisable が呼ばれない (既に無効) か、呼ばれても非アクティブなので消さずに戻るため、ここで消さないと駒が取り残される。
        /// GameObject ごと破棄されるときは子も一緒に消えるので、Clear で消すものがなくても問題ない。
        /// </summary>
        private void OnDestroy()
        {
            Clear();
        }

#if UNITY_EDITOR
        /// <summary>
        /// インスペクターでモデルやマテリアルを変えたときに表示を作り直す。
        /// OnValidate の中ではオブジェクトの生成・削除ができない (Unity が警告を出す) ため、エディタの次の更新まで遅らせる。
        /// </summary>
        private void OnValidate()
        {
            if (rebuildScheduled) return;
            rebuildScheduled = true;
            UnityEditor.EditorApplication.delayCall += RebuildAfterValidate;
        }

        /// <summary>
        /// OnValidate で予約した作り直しを行う。予約から実行までの間に、
        /// シーンを閉じたりコンポーネントを外したりして自分が消えている、または無効になっていることがあるので確かめる。
        /// </summary>
        private void RebuildAfterValidate()
        {
            rebuildScheduled = false;
            // 破棄済みの UnityEngine.Object は == null が true になる (C# の参照は残っている)
            if (this == null || !isActiveAndEnabled) return;
            Rebuild();
        }
#endif

        /// <summary>今の表示を消し、盤 (なければサンプル) の駒を生成し直す。</summary>
        private void Rebuild()
        {
            Clear();

            GameBoard shown = board ?? SampleBoard.Create(GameConfig.Standard);
            Dictionary<string, GameObject> prefabsByName = CollectPrefabsByName();

            // GameBoard は駒の一覧を公開していないので、すべてのマスを調べて駒を探す (8×8 なので十分軽い)
            for (int y = 0; y < shown.Height; y++)
            {
                for (int x = 0; x < shown.Width; x++)
                {
                    var position = new BoardPosition(x, y);
                    if (shown.TryGetPieceAt(position, out Piece piece))
                    {
                        Spawn(piece, position, prefabsByName);
                    }
                }
            }
        }

        /// <summary>
        /// 駒のモデルを生成し、マスの中心に、持ち主の向きと色で置く。
        /// モデルが見つからないときは警告を出してその駒だけ表示しない (編集中に例外でエディタを止めないため)。
        /// </summary>
        /// <param name="piece">表示する駒。</param>
        /// <param name="position">駒のいるマス。</param>
        /// <param name="prefabsByName">名前で引ける駒のモデル。</param>
        private void Spawn(Piece piece, BoardPosition position, Dictionary<string, GameObject> prefabsByName)
        {
            if (!prefabsByName.TryGetValue(piece.Kind.ToString(), out GameObject prefab))
            {
                Debug.LogWarning($"{piece.Kind} のモデルが {nameof(BoardView)} に設定されていないため、{piece} を表示しません。", this);
                return;
            }

            GameObject instance = Instantiate(prefab, transform);
            instance.name = piece.ToString();

            // 駒のモデルは台座の底面の中心が原点なので (0009)、マスの中心 (上面 Y=0) にそのまま置けば盤の上に立つ
            (float x, float z) = BoardLayout.Standard.GetSquareCenter(position);
            instance.transform.localPosition = new Vector3(x, 0f, z);
            instance.transform.localRotation = Quaternion.Euler(0f, BoardLayout.GetPieceModelYaw(piece.Owner), 0f);

            ApplyOwnerMaterial(instance, piece.Owner);
            MarkGenerated(instance);
            pieceObjects[piece] = instance;
        }

        /// <summary>
        /// 駒のすべてのレンダラーのマテリアルを、持ち主のマテリアルに差し替える (docs/decisions/0010)。
        /// 生成したインスタンスの sharedMaterials を差し替えるだけなので、モデルのアセットは変わらない。
        /// </summary>
        /// <param name="instance">生成した駒。</param>
        /// <param name="owner">駒の持ち主。</param>
        private void ApplyOwnerMaterial(GameObject instance, PlayerSide owner)
        {
            Material material = owner == PlayerSide.Player1 ? player1Material : player2Material;
            if (material == null)
            {
                Debug.LogWarning($"{owner} のマテリアルが {nameof(BoardView)} に設定されていないため、モデルの色のまま表示します。", this);
                return;
            }

            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = material;
                }
                renderer.sharedMaterials = materials;
            }
        }

        /// <summary>
        /// 生成したオブジェクトとその子すべてに <see cref="GeneratedFlags"/> を付ける。
        /// 子に付けないと、子だけがシーンに保存されて取り残されることがあるので、ルートだけでなく全部に付ける。
        /// </summary>
        /// <param name="instance">生成したオブジェクト。</param>
        private static void MarkGenerated(GameObject instance)
        {
            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.hideFlags = GeneratedFlags;
            }
        }

        /// <summary>
        /// 生成した駒をすべて消す。
        /// 対応表にあるものに加えて、子のうち保存しない印 (DontSaveInEditor) が付いたものも消す。
        /// 対応表が空でも生成物が残っている場合 (エディタでこのオブジェクトを複製した、ドメインリロードの前に消せなかった) に
        /// 重複して表示しないため。盤のモデルなど、シーンに保存される子は消さない。
        /// </summary>
        private void Clear()
        {
            foreach (GameObject obj in pieceObjects.Values)
            {
                DestroyGenerated(obj);
            }
            pieceObjects.Clear();

            // 消すと子の並びが詰まるので、後ろから調べる
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if ((child.hideFlags & HideFlags.DontSaveInEditor) != 0)
                {
                    DestroyGenerated(child);
                }
            }
        }

        /// <summary>
        /// 生成物を消す。Play 中は Destroy (フレームの終わりに消える) を使い、編集中は Destroy が使えないので DestroyImmediate を使う。
        /// Play 中に Destroy したものは今のフレームのあいだ子に残り、<see cref="Clear"/> の子の確認で再び Destroy されることがあるが、
        /// 消える予定のものへの Destroy は何も起こさないので問題ない。
        /// </summary>
        /// <param name="obj">消すオブジェクト。既に消えていれば何もしない。</param>
        private static void DestroyGenerated(GameObject obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        /// <summary>
        /// 駒のモデルを名前で引けるようにする。未設定の要素は飛ばす。
        /// 同じ名前が2つあれば先のものを使い、警告を出す (どちらが使われるかわからないと混乱するため)。
        /// </summary>
        /// <returns>モデルの名前からモデルへの対応。</returns>
        private Dictionary<string, GameObject> CollectPrefabsByName()
        {
            var result = new Dictionary<string, GameObject>();
            foreach (GameObject prefab in piecePrefabs)
            {
                if (prefab == null) continue;
                if (result.ContainsKey(prefab.name))
                {
                    Debug.LogWarning($"駒のモデル {prefab.name} が {nameof(BoardView)} に2つ設定されています。先のものを使います。", this);
                    continue;
                }
                result.Add(prefab.name, prefab);
            }
            return result;
        }
    }
}
