using Chess.Core.Pieces;
using Chess.Presentation.Ui;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chess.Presentation.Match
{
    /// <summary>
    /// 駒の選択のシーンの橋渡し (Issue #83、docs/decisions/0027)
    /// 「対戦開始」で選ばれた駒の組み合わせを共有の置き場 (<see cref="MatchSetup"/>) に渡して、盤のシーンへ移る
    /// 入力の方法は知らない 選択の画面 (<see cref="PieceSelectView"/>) が知らせる組み合わせだけを受け取るので、
    /// CPU・オンラインの相手の選択も同じ置き場に渡せる
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PieceSelectSession : MonoBehaviour
    {
        /// <summary>駒を選ぶ画面</summary>
        [SerializeField]
        private PieceSelectView view;

        /// <summary>盤のシーンと共有する置き場のアセット</summary>
        [SerializeField]
        private MatchSetup matchSetup;

        /// <summary>対戦を始める盤のシーンの名前 Scenes In Build に登録しておく</summary>
        [SerializeField]
        private string boardSceneName = "Board";

        /// <summary>有効になったときに、選択の画面の通知を受ける</summary>
        private void OnEnable()
        {
            if (view != null) view.StartRequested += OnStartRequested;
        }

        /// <summary>無効になったときに、通知を外す</summary>
        private void OnDisable()
        {
            if (view != null) view.StartRequested -= OnStartRequested;
        }

        /// <summary>選んだ組み合わせを置き場に渡し、盤のシーンへ移る</summary>
        /// <param name="player1">1P の駒</param>
        /// <param name="player2">2P の駒</param>
        private void OnStartRequested(PieceKind player1, PieceKind player2)
        {
            if (matchSetup != null) matchSetup.Submit(player1, player2);
            SceneManager.LoadScene(boardSceneName);
        }
    }
}
