using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using UnityEngine;
using UnityEngine.Serialization;

namespace Chess.Presentation.Board
{
    /// <summary>
    /// Core の盤 (<see cref="GameBoard"/>) の駒を 3D で表示する (Issue #24)。
    /// 盤のモデル (Board.fbx) はこのオブジェクトの子としてシーンに置き、駒のモデルはここで生成して子に並べる。
    /// <para>
    /// docs/decisions/0013 により、表示は差分だけ直す。駒のオブジェクトは試合の始め (初めての盤を渡されたとき) に1回だけ作り、
    /// その後は <see cref="PiecePlacementTracker"/> が求めた差分に合わせて、動いた駒の位置を変え、盤から消えた駒を非表示にする。
    /// 盤が変わる (試合を始め直す) ときも、駒のオブジェクトは破棄せず、非表示にして種類ごとの置き場に戻し、次の試合で使い回す (#117)。
    /// </para>
    /// <para>
    /// Play していないときのサンプルの表示は、このクラスではなく Editor 専用のプレビュー (Assets/Scripts/Editor/Preview) が
    /// <see cref="Show"/> を呼んで行う (0013 で 0010 の [ExecuteAlways] を見直した)。
    /// </para>
    /// <para>
    /// 位置と向きは <see cref="BoardLayout"/> (docs/decisions/0009 の座標の取り決め) で決める。
    /// 駒のモデルは PieceKind と同じ名前のものを使い (docs/decisions/0007)、持ち主で白と黒のマテリアルに差し替える (0010)。
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BoardView : MonoBehaviour, IPiecePlacementListener
    {
        /// <summary>
        /// 駒のモデル (Assets/Models/Pieces の FBX)。PieceKind と同じ名前のモデルを使う (docs/decisions/0007)。
        /// </summary>
        [SerializeField]
        [Tooltip("駒のモデル。名前を PieceKind (Pawn, Knight, Bishop, Rook, Queen, King) と一致させる。")]
        private GameObject[] piecePrefabs = new GameObject[0];

        /// <summary>先攻の人の駒に使うマテリアル (白)。以前は 1P の駒用だったので、保存済みの設定を引き継ぐ (#104)。</summary>
        [SerializeField]
        [FormerlySerializedAs("player1Material")]
        private Material whiteMaterial;

        /// <summary>後攻の人の駒に使うマテリアル (黒)。以前は 2P の駒用だったので、保存済みの設定を引き継ぐ (#104)。</summary>
        [SerializeField]
        [FormerlySerializedAs("player2Material")]
        private Material blackMaterial;

        /// <summary>前回表示したときの駒の位置を覚えておき、変わった駒だけを伝える。</summary>
        private readonly PiecePlacementTracker tracker = new PiecePlacementTracker();

        /// <summary>
        /// 生成した駒のオブジェクト。Core の駒と参照で対応付ける (docs/decisions/0007)。
        /// 盤から消えた駒のオブジェクトも、非表示にして残す (盤に戻ったときに作り直さないため)。
        /// </summary>
        private readonly Dictionary<Piece, GameObject> pieceObjects = new Dictionary<Piece, GameObject>();

        /// <summary>
        /// 使っていない駒のオブジェクトの置き場。駒の種類ごとに持ち、<see cref="Clear"/> で戻され、<see cref="Spawn"/> で取り出される (#117)。
        /// 種類ごとに分けるのは、駒選び (#83) で種類が変わっても、その種類のモデルだけを使うため。使わない種類は非表示のまま残る。
        /// </summary>
        private readonly Dictionary<PieceKind, Stack<GameObject>> idleObjects = new Dictionary<PieceKind, Stack<GameObject>>();

        /// <summary>名前で引ける駒のモデル。初めて駒を作るときに1回だけ作る。</summary>
        private Dictionary<string, GameObject> prefabsByName;

        /// <summary>今表示している盤。まだ何も表示していなければ null。</summary>
        private GameBoard board;

        /// <summary>今の表示で先攻 (白) のプレイヤー。駒の色を決める。</summary>
        private PlayerSide firstPlayer;

        /// <summary>
        /// 盤の状態を表示する。前回と同じ盤なら、変わった駒だけを直す。
        /// 前回と違う盤 (新しい試合) か先攻が違うなら、前の駒を片付けてから、すべての駒を置く (オブジェクトは使い回す)。
        /// 駒の色は先攻の人が白、後攻の人が黒。同じ試合の間は先攻が変わらないので、色も途中で変わらない (#104)。
        /// </summary>
        /// <param name="gameBoard">表示する盤。</param>
        /// <param name="first">先攻 (白) のプレイヤー。</param>
        /// <exception cref="System.ArgumentNullException"><paramref name="gameBoard"/> が null のとき。</exception>
        public void Show(GameBoard gameBoard, PlayerSide first)
        {
            if (gameBoard == null) throw new System.ArgumentNullException(nameof(gameBoard));
            if (!ReferenceEquals(board, gameBoard) || firstPlayer != first)
            {
                Clear();
                board = gameBoard;
                firstPlayer = first;
            }
            tracker.Sync(board, this);
        }

        /// <summary>
        /// 表示している駒をすべて非表示にして置き場に戻し、何も表示していない状態に戻す。新しい試合を始めるときだけ使う (操作のたびには呼ばない)。
        /// オブジェクトは破棄しないので、次の試合で <see cref="Spawn"/> が使い回す (#117)。
        /// </summary>
        public void Clear()
        {
            foreach (KeyValuePair<Piece, GameObject> pair in pieceObjects)
            {
                // 外から先に消されていることがある (Editor のプレビューの片付けなど)。消えたものは置き場に戻さない
                if (pair.Value == null) continue;
                pair.Value.SetActive(false);
                if (!idleObjects.TryGetValue(pair.Key.Kind, out Stack<GameObject> stack))
                {
                    stack = new Stack<GameObject>();
                    idleObjects.Add(pair.Key.Kind, stack);
                }
                stack.Push(pair.Value);
            }
            pieceObjects.Clear();
            tracker.Reset();
            board = null;
        }

        /// <summary>駒が盤に現れたとき。オブジェクトがあれば表示し直し、なければ作る。</summary>
        /// <param name="piece">現れた駒。</param>
        /// <param name="position">駒のいるマス。</param>
        void IPiecePlacementListener.OnPieceAppeared(Piece piece, BoardPosition position)
        {
            if (pieceObjects.TryGetValue(piece, out GameObject existing) && existing != null)
            {
                PlaceAt(existing.transform, position);
                existing.SetActive(true);
                return;
            }
            Spawn(piece, position);
        }

        /// <summary>駒が動いたとき。位置だけを変える。</summary>
        /// <param name="piece">動いた駒。</param>
        /// <param name="position">新しいマス。</param>
        void IPiecePlacementListener.OnPieceMoved(Piece piece, BoardPosition position)
        {
            if (pieceObjects.TryGetValue(piece, out GameObject obj) && obj != null)
            {
                PlaceAt(obj.transform, position);
            }
        }

        /// <summary>駒が盤から消えたとき。オブジェクトは消さずに非表示にする。</summary>
        /// <param name="piece">消えた駒。</param>
        void IPiecePlacementListener.OnPieceRemoved(Piece piece)
        {
            if (pieceObjects.TryGetValue(piece, out GameObject obj) && obj != null)
            {
                obj.SetActive(false);
            }
        }

        /// <summary>
        /// 駒のモデルを用意し、マスの中心に、持ち主の向きと色で置く。置き場に同じ種類のオブジェクトがあれば使い回し、なければ生成する (#117)。
        /// モデルが見つからないときは警告を出してその駒だけ表示しない (表示の設定漏れで試合を止めないため)。
        /// </summary>
        /// <param name="piece">表示する駒。</param>
        /// <param name="position">駒のいるマス。</param>
        private void Spawn(Piece piece, BoardPosition position)
        {
            if (prefabsByName == null) prefabsByName = CollectPrefabsByName();
            if (!prefabsByName.TryGetValue(piece.Kind.ToString(), out GameObject prefab))
            {
                Debug.LogWarning($"{piece.Kind} のモデルが {nameof(BoardView)} に設定されていないため、{piece} を表示しません。", this);
                return;
            }

            GameObject instance = TakeIdle(piece.Kind);
            if (instance == null) instance = Instantiate(prefab, transform);
            instance.SetActive(true);
            instance.name = piece.ToString();
            PlaceAt(instance.transform, position);
            instance.transform.localRotation = Quaternion.Euler(0f, BoardLayout.GetPieceModelYaw(piece.Owner), 0f);

            ApplyOwnerMaterial(instance, piece.Owner);
            pieceObjects[piece] = instance;
        }

        /// <summary>置き場から、その種類の使っていないオブジェクトを1つ取り出す。</summary>
        /// <param name="kind">駒の種類。</param>
        /// <returns>取り出したオブジェクト。なければ null。</returns>
        private GameObject TakeIdle(PieceKind kind)
        {
            if (!idleObjects.TryGetValue(kind, out Stack<GameObject> stack)) return null;
            while (stack.Count > 0)
            {
                GameObject obj = stack.Pop();
                // 外から消されたものは飛ばす
                if (obj != null) return obj;
            }
            return null;
        }

        /// <summary>
        /// 駒をマスの中心に置く。駒のモデルは台座の底面の中心が原点なので (0009)、マスの中心 (上面 Y=0) にそのまま置けば盤の上に立つ。
        /// </summary>
        /// <param name="pieceTransform">駒の Transform。</param>
        /// <param name="position">置くマス。</param>
        private static void PlaceAt(Transform pieceTransform, BoardPosition position)
        {
            (float x, float z) = BoardLayout.Standard.GetSquareCenter(position);
            pieceTransform.localPosition = new Vector3(x, 0f, z);
        }

        /// <summary>
        /// 駒のすべてのレンダラーのマテリアルを、持ち主の色 (先攻なら白、後攻なら黒) のマテリアルに差し替える (docs/decisions/0010)。
        /// 生成したインスタンスの sharedMaterials を差し替えるだけなので、モデルのアセットは変わらず、マテリアルの複製も作らない。
        /// 使い回すと前の試合の色が残るので、駒を置くたびに行う (#117)。
        /// </summary>
        /// <param name="instance">生成した駒。</param>
        /// <param name="owner">駒の持ち主。</param>
        private void ApplyOwnerMaterial(GameObject instance, PlayerSide owner)
        {
            Material material = PieceColorRule.IsWhite(owner, firstPlayer) ? whiteMaterial : blackMaterial;
            if (material == null)
            {
                Debug.LogWarning($"{owner} の駒の色のマテリアルが {nameof(BoardView)} に設定されていないため、モデルの色のまま表示します。", this);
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
