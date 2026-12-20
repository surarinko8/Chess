using UnityEngine;

namespace Chess.Presentation
{
    /// <summary>
    /// スクリプトが生成して表示するオブジェクト (強調表示の板、メッセージの UI) の後片付けの共通処理。
    /// docs/decisions/0010 の「生成物は保存しない・OnEnable で作り OnDisable で消す・取り残しは子を調べて消す」の約束を、
    /// BoardView 以外の表示でも同じ形で守るためにまとめた。
    /// </summary>
    internal static class GeneratedObjects
    {
        /// <summary>
        /// 生成物に付ける HideFlags。シーンにもビルドにも保存せず、インスペクターでも編集させない。
        /// HideFlags.DontSave は使わない。DontUnloadUnusedAsset が含まれ、シーンを閉じても残る (取り残される) ため (docs/decisions/0010)。
        /// </summary>
        public const HideFlags Flags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild | HideFlags.NotEditable;

        /// <summary>
        /// オブジェクトとその子すべてに <see cref="Flags"/> を付ける。
        /// 子に付けないと子だけがシーンに保存されて取り残されることがあるので、ルートだけでなく全部に付ける。
        /// </summary>
        /// <param name="root">生成したオブジェクト。</param>
        public static void Mark(GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.hideFlags = Flags;
            }
        }

        /// <summary>
        /// 生成物を消す。Play 中は Destroy (フレームの終わりに消える)、編集中は Destroy が使えないので DestroyImmediate を使う。
        /// </summary>
        /// <param name="obj">消すオブジェクト。既に消えていれば何もしない。</param>
        public static void Destroy(GameObject obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                Object.Destroy(obj);
            }
            else
            {
                Object.DestroyImmediate(obj);
            }
        }

        /// <summary>
        /// 親の子のうち、生成物の印 (DontSaveInEditor) が付いたものをすべて消す。
        /// ドメインリロードの前に消せなかったものや、複製で増えたものが残っていても、重複して表示しないため。
        /// シーンに保存される子は消さない。
        /// </summary>
        /// <param name="parent">調べる親。</param>
        public static void ClearChildren(Transform parent)
        {
            // 消すと子の並びが詰まるので、後ろから調べる
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                if ((child.hideFlags & HideFlags.DontSaveInEditor) != 0)
                {
                    Destroy(child);
                }
            }
        }
    }
}
