using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using UnityEngine;

namespace Chess.Presentation.Match
{
    /// <summary>
    /// 駒の選択のシーンと盤のシーンで共有する、対戦の設定の置き場 (Issue #83、docs/decisions/0027)
    /// アセット (Assets/Settings/MatchSetup.asset) は 1 つで、両方のシーンのコンポーネントが同じものを指す
    /// <para>
    /// 選んだ駒は保存しない欄 (<see cref="SelectionHandoff"/>) に持つ シリアライズする欄がないので、
    /// エディタで再生してもアセットのファイルは書き換わらず、選択がファイルに残らない
    /// 盤のシーンが <see cref="TryConsume"/> で読むと消えるので、盤のシーンを単独で開いたときは、前の選択ではなく既定の駒で動く
    /// </para>
    /// </summary>
    [CreateAssetMenu(fileName = "MatchSetup", menuName = "Chess/Match Setup")]
    public sealed class MatchSetup : ScriptableObject
    {
        /// <summary>
        /// 交互操作モード (開発用) (Issue #145、docs/decisions/0038)。オンなら、手番の人 (初期配置では置く人) のカメラに切り替える
        /// エディタと開発用ビルド (Debug.isDebugBuild) でだけ効き、製品のビルドでは常にオフと同じ オフなら 1P の視点のまま
        /// </summary>
        [SerializeField]
        [Tooltip("交互操作モード (開発用)。オンなら手番の人のカメラに切り替える。エディタと開発用ビルドだけで効く。オフなら 1P の視点のまま。")]
        private bool alternatingMode = true;

        /// <summary>渡された組み合わせ 保存しないので、ドメインの再読み込みやアプリの終了で消える 遅延して作る (保存しない参照型はアセットの読み込み時に作られないため)</summary>
        [System.NonSerialized]
        private SelectionHandoff handoff;

        /// <summary>交互操作モード (開発用) のチェックボックスの値 実際に効くかは <see cref="ViewpointRule.IsAlternating"/> で決まる</summary>
        public bool AlternatingMode => alternatingMode;

        /// <summary>選んだ駒の組み合わせを渡す 選択のシーンが対戦を始めるときに呼ぶ</summary>
        /// <param name="player1">1P の駒</param>
        /// <param name="player2">2P の駒</param>
        public void Submit(PieceKind player1, PieceKind player2)
        {
            (handoff ?? (handoff = new SelectionHandoff())).Submit(player1, player2);
        }

        /// <summary>渡された組み合わせを受け取り、消す 盤のシーンが始まるときに 1 回呼ぶ</summary>
        /// <param name="player1">1P の駒</param>
        /// <param name="player2">2P の駒</param>
        /// <returns>受け取れたら true 選択がなければ false (呼んだ側は既定の駒を使う)</returns>
        public bool TryConsume(out PieceKind player1, out PieceKind player2)
        {
            if (handoff != null) return handoff.TryConsume(out player1, out player2);
            player1 = default;
            player2 = default;
            return false;
        }
    }
}
