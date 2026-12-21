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
    /// 仮のもの: ターンの進行・先攻後攻・初期配置・コストの量は未実装または未決定 (#23、Q-03) のため、
    /// ここでサンプルの盤面 (<see cref="SampleBoard"/>) と固定のコストで始める。#23 でターン進行ができたら、
    /// 試合の状態はそちらが持ち、このクラスは表示と操作の橋渡しだけにする (docs/decisions/0011)。
    /// </para>
    /// <para>
    /// 入力の方法は知らない。<see cref="ISquareSelectionHandler"/> を通して選ばれたマスだけを受け取るので、
    /// CPU・オンライン・開発用の交互操作も同じ流れに乗せられる。
    /// </para>
    /// <para>
    /// Play していないときのサンプルの表示 (撮影用) は、Editor 専用のプレビュー (Assets/Scripts/Editor/Preview) が
    /// <see cref="StartSession(int)"/> と <see cref="OnSquareSelected"/> を呼んで、実際の操作と同じ経路で作る (docs/decisions/0013)。
    /// このクラスは編集中には動かない ([ExecuteAlways] にしない)。
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MatchSession : MonoBehaviour, ISquareSelectionHandler
    {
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

        /// <summary>視点を切り替えるカメラ。null なら視点は切り替えない。</summary>
        [SerializeField]
        private CameraRig cameraRig;

        /// <summary>
        /// Play の開始時に、初期配置から始めるか (Issue #54)。false なら、従来どおりサンプルの盤面で始める。
        /// 既定は有効 (試合の始めに初期配置をする)。
        /// </summary>
        [SerializeField]
        private bool startWithPlacement = true;

        /// <summary>
        /// 初期配置で 1P が置く駒の種類。駒の選択 (#27) ができるまでの仮の値。
        /// </summary>
        [SerializeField]
        private PieceKind player1Kind = PieceKind.Knight;

        /// <summary>初期配置で 2P が置く駒の種類。駒の選択 (#27) ができるまでの仮の値。</summary>
        [SerializeField]
        private PieceKind player2Kind = PieceKind.Queen;

        /// <summary>移動モードの間、真上の視点にするか (Issue #41、docs/decisions/0014)。既定は有効。</summary>
        [SerializeField]
        private bool topDownInMoveMode = true;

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

        /// <summary>今の盤。<see cref="StartSession()"/> の前は null。</summary>
        private GameBoard board;

        /// <summary>移動モードの状態。<see cref="StartSession()"/> の前と、初期配置の間は null。</summary>
        private MoveController controller;

        /// <summary>初期配置の状態。初期配置でないとき (サンプルの盤面で始めたとき、配置が終わったあと) は null。</summary>
        private PlacementController placement;

        /// <summary>1ターンのコスト。初期配置が終わって移動モードを始めるときに使う。</summary>
        private int currentCostForTurn;

        /// <summary>初期配置の間か。</summary>
        public bool IsPlacing => placement != null;

        /// <summary>今の盤。<see cref="StartSession()"/> の前は null。</summary>
        public GameBoard Board => board;

        /// <summary>操作するプレイヤー。<see cref="StartSession()"/> の前は 1P。</summary>
        public PlayerSide ActivePlayer =>
            placement != null ? placement.CurrentPlayer : controller != null ? controller.ActivePlayer : PlayerSide.Player1;

        /// <summary>Play の開始時に、インスペクターのコストで試合を始める。</summary>
        private void Start()
        {
            if (startWithPlacement) StartPlacement();
            else StartSession();
        }

        /// <summary>有効に戻ったときに、入力の届け先を戻す (最初の有効化では Start の前なので、まだ試合がなく何もしない)。</summary>
        private void OnEnable()
        {
            if (board != null && boardInput != null) boardInput.Configure(this, board.Width, board.Height);
        }

        /// <summary>無効になったときに、入力の届け先を外す (無効な状態の操作を受けないため)。</summary>
        private void OnDisable()
        {
            if (boardInput != null) boardInput.Configure(null, 0, 0);
        }

        /// <summary>インスペクターで設定した 1 ターンのコストで、試合を始める。</summary>
        public void StartSession()
        {
            StartSession(costPerTurn);
        }

        /// <summary>
        /// 空の盤で初期配置を始める。1P、2P の順に、自分の手前の列のマスを選んで駒を1つずつ置き、
        /// 置き終えたら移動モードの操作 (<see cref="MoveController"/>) に移る。
        /// 順番と相手の配置の見え方は #8 が決まるまでの仮の扱い (1P→2P の順、互いの配置が見える)。
        /// </summary>
        public void StartPlacement()
        {
            StartPlacement(costPerTurn);
        }

        /// <summary>指定のコストで初期配置を始める。配置が終わったあとの移動モードで使うコスト。</summary>
        /// <param name="costForTurn">1ターンのコストの量。0 以上。</param>
        /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="costForTurn"/> が負のとき。</exception>
        public void StartPlacement(int costForTurn)
        {
            if (costForTurn < 0) throw new System.ArgumentOutOfRangeException(nameof(costForTurn), costForTurn, "コストは 0 以上。");
            GameConfig config = GameConfig.Standard;
            board = new GameBoard(config);
            currentCostForTurn = costForTurn;
            controller = null;
            // 置く順は 1P→2P (仮、#8)
            placement = new PlacementController(board, new[]
            {
                new Piece(player1Kind, PlayerSide.Player1, config),
                new Piece(player2Kind, PlayerSide.Player2, config),
            });
            PrepareView();
            RefreshHighlight();
        }

        /// <summary>
        /// サンプルの盤面と、指定のコストで試合の状態を作り、表示と入力に渡す。
        /// 表示の部品 (駒、強調表示の板) はここで1回だけ作り、以降の操作では作らない (docs/decisions/0013)。
        /// </summary>
        /// <param name="costForTurn">1ターンのコストの量。0 以上。</param>
        /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="costForTurn"/> が負のとき。</exception>
        public void StartSession(int costForTurn)
        {
            GameConfig config = GameConfig.Standard;
            board = SampleBoard.Create(config);
            placement = null;
            currentCostForTurn = costForTurn;
            controller = CreateMoveController(PlayerSide.Player1);
            PrepareView();
        }

        /// <summary>現在の盤と 1 ターンのコストで、移動モードの状態を作る。</summary>
        /// <param name="activePlayer">操作するプレイヤー。</param>
        /// <returns>移動モードの状態。</returns>
        private MoveController CreateMoveController(PlayerSide activePlayer)
        {
            var cost = new TurnCost(new FixedCostSupply(currentCostForTurn));
            cost.StartTurn(1);
            return new MoveController(board, cost, activePlayer);
        }

        /// <summary>表示と入力を今の盤に合わせて準備する。強調表示の板は最初の1回だけ作られる。</summary>
        private void PrepareView()
        {
            if (highlightView != null)
            {
                highlightView.Build(board.Width, board.Height);
                highlightView.Hide();
            }
            if (messageView != null) messageView.Hide();
            if (cameraRig != null) cameraRig.SnapTo(CameraViewKind.Oblique);
            if (boardView != null) boardView.Show(board);
            if (boardInput != null) boardInput.Configure(this, board.Width, board.Height);
        }

        /// <summary>マスが選ばれたとき。移動モードの遷移を Core の判定で行い、結果を表示に反映する。</summary>
        /// <param name="position">選ばれたマス。</param>
        public void OnSquareSelected(BoardPosition position)
        {
            if (placement != null)
            {
                ApplyPlacement(placement.SelectSquare(position));
                return;
            }
            if (controller == null) return;
            Apply(controller.SelectSquare(position));
        }

        /// <summary>盤の外が選ばれたとき。移動モードを抜け、メッセージも消す (Cancelled のときと同じ)。</summary>
        public void OnSelectionCleared()
        {
            if (placement != null || controller == null) return;
            controller.Cancel();
            if (messageView != null) messageView.Hide();
            RefreshHighlight();
            RefreshCamera();
        }

        /// <summary>
        /// 初期配置の結果を表示に反映する。置けたら駒の表示と、次の人の置けるマスの強調表示を直す。
        /// 置けなかったときは盤が変わらないので、何も直さない。最後の駒を置いたら移動モードに移る。
        /// </summary>
        /// <param name="result">何が起きたか。</param>
        private void ApplyPlacement(PlacementResult result)
        {
            if (result == PlacementResult.Rejected || result == PlacementResult.Ignored) return;
            if (boardView != null) boardView.Show(board);
            if (result == PlacementResult.Completed)
            {
                placement = null;
                controller = CreateMoveController(PlayerSide.Player1);
            }
            RefreshHighlight();
        }

        /// <summary>操作の結果を表示に反映する。</summary>
        /// <param name="result">何が起きたか。</param>
        private void Apply(SquareSelectionResult result)
        {
            switch (result)
            {
                case SquareSelectionResult.Moved:
                    // 駒の位置が変わったので、駒の表示を直す (動いた駒の位置だけが変わる)
                    if (boardView != null) boardView.Show(board);
                    if (messageView != null) messageView.Hide();
                    break;
                case SquareSelectionResult.InsufficientCost:
                    // 移動モードに入らず、板も出さずに、理由を出す
                    if (messageView != null) messageView.Show(InsufficientCostMessage, messageSeconds);
                    break;
                case SquareSelectionResult.NoDestination:
                    if (messageView != null) messageView.Show(NoDestinationMessage, messageSeconds);
                    break;
                case SquareSelectionResult.EnteredMoveMode:
                case SquareSelectionResult.Cancelled:
                    if (messageView != null) messageView.Hide();
                    break;
            }
            RefreshHighlight();
            RefreshCamera();
        }

        /// <summary>
        /// 移動モードなら真上、そうでなければ斜め見下ろしにする。移動モードの状態から決めるので、
        /// コスト不足や動けない駒で移動モードに入らなかったときは、視点は変わらない (CameraRig は同じ視点への指定を無視する)。
        /// </summary>
        private void RefreshCamera()
        {
            if (cameraRig == null || !topDownInMoveMode) return;
            cameraRig.SetView(controller.IsMoveMode ? CameraViewKind.TopDown : CameraViewKind.Oblique);
        }

        /// <summary>移動モードなら強調表示を出し、そうでなければ消す。</summary>
        private void RefreshHighlight()
        {
            if (highlightView == null) return;
            if (placement != null)
            {
                highlightView.Show(placement.PlaceablePositions);
            }
            else if (controller != null && controller.IsMoveMode)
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
