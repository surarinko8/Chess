using Chess.Core.Board;
using Chess.Core.Config;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using Chess.Presentation.Board;
using Chess.Presentation.Layout;
using Chess.Presentation.Ui;
using UnityEngine;

namespace Chess.Presentation.Match
{
    /// <summary>
    /// 試合の状態 (盤とコスト) の仮の持ち主で、選ばれたマスを移動モード (<see cref="MoveController"/>) に渡し、結果を表示に反映する (Issue #25)。
    /// <para>
    /// 仮のもの: ターンの進行・先攻後攻・初期配置・コストの量は未実装または未決定 (#23、#39、Q-03) のため、
    /// ここでサンプルの盤面 (<see cref="SampleBoard"/>) と固定のコストで始める。#23 でターン進行ができたら、
    /// 試合の状態はそちらが持ち、このクラスは表示と操作の橋渡しだけにする (docs/decisions/0011)。
    /// </para>
    /// <para>
    /// 入力の方法は知らない。<see cref="ISquareSelectionHandler"/> を通して選ばれたマスだけを受け取るので、
    /// CPU・オンライン・開発用の交互操作も同じ流れに乗せられる。
    /// </para>
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class MatchSession : MonoBehaviour, ISquareSelectionHandler
    {
        /// <summary>
        /// Play していないとき (スクリーンショット用) に見せる状態。Play 中は無視して、実際の操作で表示する。
        /// </summary>
        public enum PreviewState
        {
            /// <summary>何も選んでいない普通の状態。</summary>
            None,

            /// <summary>操作するプレイヤーの駒を選んだ移動モード (移動先の板が出る)。</summary>
            MoveMode,

            /// <summary>コストが 0 のときに駒を選んだ状態 (コスト不足のメッセージが出る)。</summary>
            InsufficientCost
        }

        /// <summary>コスト不足のときに出すメッセージ (Issue #25 でユーザーが指定した文言)。</summary>
        private const string InsufficientCostMessage = "コストが不足していて、移動できません";

        /// <summary>動ける先がないときに出すメッセージ。仕様に決まりがない補助の表示で、文言は仮。</summary>
        private const string NoDestinationMessage = "この駒は動けるマスがありません";

        /// <summary>駒を表示する。</summary>
        [SerializeField]
        private BoardView boardView;

        /// <summary>盤へのクリックを受ける入力。</summary>
        [SerializeField]
        private BoardInput boardInput;

        /// <summary>移動先の強調表示。</summary>
        [SerializeField]
        private SquareHighlightView highlightView;

        /// <summary>メッセージの表示。</summary>
        [SerializeField]
        private MessageView messageView;

        /// <summary>
        /// 1ターンのコストの量。仮の値で、仕様では未決定 (Q-03)。決まったら GameConfig か ICostSupply の実装から渡す。
        /// 移動は 1 コストなので、動作確認では 1 以上にする。
        /// </summary>
        [SerializeField]
        [Min(0)]
        private int costPerTurn = 3;

        /// <summary>メッセージを出しておく秒数。</summary>
        [SerializeField]
        [Min(0.5f)]
        private float messageSeconds = 3f;

        /// <summary>Play していないときに見せる状態。スクリーンショットで確認するためのもの。</summary>
        [SerializeField]
        private PreviewState editorPreview;

        /// <summary>今の盤。</summary>
        private GameBoard board;

        /// <summary>移動モードの状態。</summary>
        private MoveController controller;

#if UNITY_EDITOR
        /// <summary>OnValidate からの作り直しを予約済みか (BoardView と同じ。続けて値が変わっても何度も予約しないため)。</summary>
        [System.NonSerialized]
        private bool restartScheduled;
#endif

        /// <summary>有効になったときに、サンプルの盤面で試合の状態を作り直す。</summary>
        private void OnEnable()
        {
            StartSession();
        }

        /// <summary>無効になったときに、入力の届け先を外す (無効な状態の操作を受けないため)。</summary>
        private void OnDisable()
        {
            if (boardInput != null) boardInput.Configure(null, 0, 0);
        }

#if UNITY_EDITOR
        /// <summary>インスペクターで値を変えたときに作り直す。OnValidate の中では生成・削除ができないので、エディタの次の更新まで遅らせる。</summary>
        private void OnValidate()
        {
            if (restartScheduled) return;
            restartScheduled = true;
            UnityEditor.EditorApplication.delayCall += RestartAfterValidate;
        }

        /// <summary>OnValidate で予約した作り直しを行う。予約の間に自分が消えたり無効になったりしていないか確かめる。</summary>
        private void RestartAfterValidate()
        {
            restartScheduled = false;
            if (this == null || !isActiveAndEnabled) return;
            StartSession();
        }
#endif

        /// <summary>
        /// サンプルの盤面とコストで試合の状態を作り、表示と入力に渡す。
        /// 編集中は、<see cref="editorPreview"/> の状態も作る。
        /// </summary>
        private void StartSession()
        {
            GameConfig config = GameConfig.Standard;
            board = SampleBoard.Create(config);
            var cost = new TurnCost(new FixedCostSupply(costPerTurn));
            cost.StartTurn(1);
            controller = new MoveController(board, cost, PlayerSide.Player1);

            if (highlightView != null) highlightView.Hide();
            if (messageView != null) messageView.Hide();
            if (boardView != null) boardView.Show(board);
            if (boardInput != null) boardInput.Configure(this, board.Width, board.Height);

            if (!Application.isPlaying) ApplyPreview(cost);
        }

        /// <summary>
        /// 編集中に見せる状態を作る。実際の操作 (駒のマスを選ぶ) と同じ経路を通すので、見た目が実際の操作の結果と食い違わない。
        /// </summary>
        /// <param name="cost">コストの残り。コスト不足の状態を作るときに使い切る。</param>
        private void ApplyPreview(TurnCost cost)
        {
            if (editorPreview == PreviewState.None) return;
            if (editorPreview == PreviewState.InsufficientCost) cost.TryPay(cost.Remaining);

            // 操作するプレイヤーの駒を1つ探して、そのマスを選ぶ
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    var position = new BoardPosition(x, y);
                    if (board.TryGetPieceAt(position, out Piece piece) && piece.Owner == controller.ActivePlayer)
                    {
                        OnSquareSelected(position);
                        return;
                    }
                }
            }
        }

        /// <summary>マスが選ばれたとき。移動モードの遷移を Core の判定で行い、結果を表示に反映する。</summary>
        /// <param name="position">選ばれたマス。</param>
        public void OnSquareSelected(BoardPosition position)
        {
            if (controller == null) return;
            Apply(controller.SelectSquare(position));
        }

        /// <summary>盤の外が選ばれたとき。移動モードを抜け、メッセージも消す (Cancelled のときと同じ)。</summary>
        public void OnSelectionCleared()
        {
            if (controller == null) return;
            controller.Cancel();
            messageView?.Hide();
            RefreshHighlight();
        }

        /// <summary>操作の結果を表示に反映する。</summary>
        /// <param name="result">何が起きたか。</param>
        private void Apply(SquareSelectionResult result)
        {
            switch (result)
            {
                case SquareSelectionResult.Moved:
                    // 駒の位置が変わったので、駒の表示を作り直す
                    if (boardView != null) boardView.Show(board);
                    messageView?.Hide();
                    break;
                case SquareSelectionResult.InsufficientCost:
                    // 移動モードに入らず、板も出さずに、理由を出す
                    messageView?.Show(InsufficientCostMessage, messageSeconds);
                    break;
                case SquareSelectionResult.NoDestination:
                    messageView?.Show(NoDestinationMessage, messageSeconds);
                    break;
                case SquareSelectionResult.EnteredMoveMode:
                case SquareSelectionResult.Cancelled:
                    messageView?.Hide();
                    break;
            }
            RefreshHighlight();
        }

        /// <summary>移動モードなら強調表示を出し、そうでなければ消す。</summary>
        private void RefreshHighlight()
        {
            if (highlightView == null) return;
            if (controller.IsMoveMode)
            {
                highlightView.Show(controller.SelectedPosition, controller.MovablePositions);
            }
            else
            {
                highlightView.Hide();
            }
        }
    }
}
