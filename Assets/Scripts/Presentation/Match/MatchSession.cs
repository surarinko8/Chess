using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using Chess.Presentation.Board;
using Chess.Presentation.Layout;
using Chess.Presentation.Ui;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Chess.Presentation.Match
{
    /// <summary>
    /// 試合 (<see cref="Match{TCard}"/>) を持ち、選ばれたマスを操作の状態 (初期配置の <see cref="PlacementController"/>、
    /// 移動モードの <see cref="MoveController"/>) に渡して、結果を表示に反映する橋渡し (Issue #25、#73)。
    /// 盤・コスト・手番・試合の終わりは試合が持ち、判定もそちらに任せる (docs/decisions/0011 の 6-A、0019)。ここではルールを判定しない。
    /// <para>
    /// 試合は初期配置が済んだ盤で作る (docs/decisions/0019)。そのため初期配置の間は試合がなく、配置を終えたときに作る。
    /// </para>
    /// <para>
    /// 仮のもの (決まったら差し替える):
    /// 開発用の交互操作 (#14) として、1 つの画面で「手番を終える」ボタンを押して 1P と 2P が交代しながら操作する (#80)。
    /// 先攻は乱数で決まる (Q-06)。手番・ターン数・コスト・体力の常時表示は HUD (<see cref="HudView"/>、#81)。手番が替わったときの一時メッセージも残す。
    /// 山札は仮の山札 (<see cref="TrialDeck"/>: 駒のデッキタイプと共通のカードを 3 枚ずつ、30 枚まで、#26 のユーザーの判断) デッキを組む仕組みができたら差し替える
    /// 1 ターンのコストの量はインスペクターの値 (Q-03)。
    /// 手番の人の手札を画面下に出し (<see cref="HandView"/>)、選んだカードを「使用する」かドラッグアンドドロップで使う (#26、<see cref="CardUseController"/>)
    /// 初期配置の順番は 1P→2P (Q-08)。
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

        /// <summary>満タンの駒に回復カードを使う前の確認の文 (#26 のユーザーの判断)</summary>
        private const string NoEffectConfirmMessage = "効果がありませんが、使用しますか？";

        /// <summary>コストが足りないカードを使おうとしたときのメッセージ 移動のコスト不足 (Issue #25) に文言をそろえた</summary>
        private const string CardInsufficientCostMessage = "コストが不足していて、使用できません";

        /// <summary>行き先を選ぶ段階に入ったときのメッセージ (#130) 文言は仮</summary>
        private const string CardNeedsDestinationMessage = "行き先のマスを選んでください";

        /// <summary>千鳥足の行軍の 1 回目のあとに出すメッセージ (#130) 文言は仮</summary>
        private const string FollowUpMessage = "もう一度動けます";

        /// <summary>効果を与えられないカードを使おうとしたときのメッセージ 文言は仮</summary>
        private const string CardCannotApplyMessage = "今はこのカードを使えません";

        /// <summary>駒を表示する。</summary>
        [SerializeField]
        private BoardView boardView;

        /// <summary>盤へのクリックを受ける入力。</summary>
        [SerializeField]
        private BoardInput boardInput;

        /// <summary>移動先の強調表示。</summary>
        [SerializeField]
        private SquareHighlightView highlightView;

        /// <summary>
        /// 「手番を終える」ボタン。シーンの Prefab (Assets/Prefabs/Ui/TurnUi.prefab) 内のものを指す。null ならボタンなしで動く。
        /// 試合の間だけ押せる。
        /// </summary>
        [SerializeField]
        private Button endTurnButton;

        /// <summary>メッセージの表示。</summary>
        [SerializeField]
        private MessageView messageView;

        /// <summary>
        /// 手番の人の手札の表示 (Issue #26) シーンの Prefab (Assets/Prefabs/Ui/HandUi.prefab) 内のものを指す null なら手札を出さない
        /// 操作の結果を反映するとき (試合の開始、移動、カードの使用、手番を終える) にここから手札を渡す (docs/decisions/0023)
        /// </summary>
        [SerializeField]
        private HandView handView;

        /// <summary>
        /// 使う前の確認 (「はい」「いいえ」、Issue #26) シーンの Prefab (Assets/Prefabs/Ui/ConfirmUi.prefab) 内のものを指す
        /// null なら確認を出さずに「はい」として使う
        /// </summary>
        [SerializeField]
        private ConfirmDialogView confirmDialog;

        /// <summary>
        /// 手番・ターン数・コスト・体力の常時表示 (Issue #81)。null なら出さない。
        /// 値は操作の結果を反映するとき (試合の開始、移動、手番を終える) にここから渡し、変わったときだけ更新する (docs/decisions/0012)。
        /// </summary>
        [SerializeField]
        private HudView hudView;

        /// <summary>
        /// 試合の結果と「もう一度」(Issue #82)。null なら出さない。
        /// 試合が終わったことを反映するとき (手番を終える、<see cref="RefreshState"/>) に、ここへ結果を渡す (docs/decisions/0023)。
        /// </summary>
        [SerializeField]
        private ResultView resultView;

        /// <summary>
        /// 駒の選択のシーンとの受け渡し (Issue #83、docs/decisions/0027) 始まるときに、選ばれた駒があれば 1P と 2P の駒に使う
        /// null か、選ばれた駒がなければ (盤のシーンを単独で開いたとき) インスペクターの駒を使う
        /// </summary>
        [SerializeField]
        private MatchSetup matchSetup;

        /// <summary>結果の「駒を選び直す」で戻る、駒の選択のシーンの名前 Scenes In Build に登録しておく</summary>
        [SerializeField]
        private string selectSceneName = "PieceSelect";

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
        /// 初期配置で 1P が置く駒の種類 駒の選択のシーン (#83) を通さずに始めたときの既定の値
        /// </summary>
        [SerializeField]
        private PieceKind player1Kind = PieceKind.Knight;

        /// <summary>初期配置で 2P が置く駒の種類 駒の選択のシーン (#83) を通さずに始めたときの既定の値</summary>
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

        /// <summary>今の盤。初期配置の間は配置中の盤、そのあとは試合の盤。<see cref="StartSession()"/> の前は null。</summary>
        private GameBoard board;

        /// <summary>試合。<see cref="StartSession()"/> の前と、初期配置の間は null。</summary>
        private Match<Card> match;

        /// <summary>移動モードの状態。試合と同時に作り、試合がないあいだは null。</summary>
        private MoveController controller;

        /// <summary>手札のカードを選んで使う操作の状態 (#26) 試合と同時に作り、試合がないあいだは null</summary>
        private CardUseController cardController;

        /// <summary>手札のカードごとの使えるか 手札を出すたびに作らず使い回す (docs/decisions/0016)</summary>
        private readonly List<CardUsability> usabilities = new List<CardUsability>();

        /// <summary>
        /// 山札のシャッフルに使う乱数 撮影のプレビューが乱数を渡したときはそれを使い、手札を毎回同じにする (乱数は注入する、docs/architecture.md)
        /// null なら試合を作るときに実行ごとに違う乱数を作る
        /// </summary>
        private System.Random shuffleRandom;

        /// <summary>初期配置で 1P が置く駒。配置を終えたときに、試合の 1P の駒として渡す。</summary>
        private Piece placingPlayer1Piece;

        /// <summary>初期配置で 2P が置く駒。配置を終えたときに、試合の 2P の駒として渡す。</summary>
        private Piece placingPlayer2Piece;

        /// <summary>初期配置の状態。初期配置でないとき (サンプルの盤面で始めたとき、配置が終わったあと) は null。</summary>
        private PlacementController placement;

        /// <summary>今の試合の先攻 (白)。初期配置を始める前、またはサンプルの試合を始める前に決め、試合を終えるまで変えない (#104)。</summary>
        private PlayerSide firstPlayer;

        /// <summary>1ターンのコスト。初期配置が終わって試合を作るときに使う。</summary>
        private int currentCostForTurn;

        /// <summary>手番が替わったときのメッセージの形。{0} は手番になった人。仕様に決まりがない補助の表示で、文言は仮。</summary>
        private const string TurnChangedFormat = "{0} の手番です";

        /// <summary>インスペクターで設定した 1 ターンのコスト。撮影のプレビューが、同じコストで乱数だけ指定して始めるために読む。</summary>
        public int CostPerTurn => costPerTurn;

        /// <summary>初期配置の間か。</summary>
        public bool IsPlacing => placement != null;

        /// <summary>今の盤。<see cref="StartSession()"/> の前は null。</summary>
        public GameBoard Board => board;

        /// <summary>手番の人の手札 試合がないあいだ (初期配置の間) は空 撮影のプレビューが、見せたいカードを探すのに使う</summary>
        public IReadOnlyList<Card> ActiveHand =>
            match != null ? (IReadOnlyList<Card>)match.GetPlayer(match.ActivePlayer).Hand : System.Array.Empty<Card>();

        /// <summary>光らせている行き先の候補 (移動補助カードの候補か、千鳥足の行軍の 2 回目の候補) 撮影のプレビューが、候補のマスを選ぶのに使う 候補がなければ空</summary>
        public IReadOnlyList<BoardPosition> DestinationPositions =>
            cardController != null ? cardController.DestinationPositions : System.Array.Empty<BoardPosition>();

        /// <summary>操作するプレイヤー。初期配置の間は次に置く人、試合が始まったら手番の人。<see cref="StartSession()"/> の前は 1P。</summary>
        public PlayerSide ActivePlayer =>
            placement != null ? placement.CurrentPlayer : match != null ? match.ActivePlayer : PlayerSide.Player1;

        /// <summary>Play の開始時に、インスペクターのコストで試合を始める。</summary>
        private void Start()
        {
            // 駒の選択のシーンから来たときだけ、選ばれた駒に替える 受け取ると消えるので、次に単独で開いたときは既定の駒に戻る (0027)
            if (matchSetup != null && matchSetup.TryConsume(out PieceKind selected1, out PieceKind selected2))
            {
                player1Kind = selected1;
                player2Kind = selected2;
            }
            if (startWithPlacement) StartPlacement();
            else StartSession();
        }

        /// <summary>有効に戻ったときに、入力の届け先を戻し、ボタンを結ぶ (最初の有効化では Start の前なので、まだ試合がなく何もしない)。</summary>
        private void OnEnable()
        {
            if (endTurnButton != null) endTurnButton.onClick.AddListener(EndTurn);
            if (resultView != null)
            {
                resultView.RetryRequested += Restart;
                resultView.ReselectRequested += ReturnToSelect;
            }
            if (handView != null)
            {
                handView.CardClicked += SelectHandCard;
                handView.CancelRequested += CancelCardSelection;
                handView.DragStarted += OnCardDragStarted;
                handView.DragEnded += OnCardDragEnded;
                handView.UseRequested += RequestCardUse;
                handView.StopRequested += StopFollowUp;
                handView.BackRequested += BackFromDestination;
            }
            if (board != null && boardInput != null) boardInput.Configure(this, board.Width, board.Height);
        }

        /// <summary>無効になったときに、入力の届け先を外す (無効な状態の操作を受けないため)。</summary>
        private void OnDisable()
        {
            if (boardInput != null) boardInput.Configure(null, 0, 0);
            if (endTurnButton != null) endTurnButton.onClick.RemoveListener(EndTurn);
            if (resultView != null)
            {
                resultView.RetryRequested -= Restart;
                resultView.ReselectRequested -= ReturnToSelect;
            }
            if (handView != null)
            {
                handView.CardClicked -= SelectHandCard;
                handView.CancelRequested -= CancelCardSelection;
                handView.DragStarted -= OnCardDragStarted;
                handView.DragEnded -= OnCardDragEnded;
                handView.UseRequested -= RequestCardUse;
                handView.StopRequested -= StopFollowUp;
                handView.BackRequested -= BackFromDestination;
            }
        }

        /// <summary>
        /// 手番を終えて相手の手番にする (「手番を終える」ボタン)。試合の前 (初期配置の間) と終わったあとは何もしない。
        /// 手番が替わったら移動モードの選択とハイライトを消し、誰の手番になったかをメッセージで出す。
        /// 手番を終えられるかの判定は Core (<see cref="Match{TCard}.EndTurn"/>) に任せる。
        /// </summary>
        public void EndTurn()
        {
            if (match == null || controller == null) return;
            // 確認の途中は幕でボタンを押せないが、念のため確認の答えを待つ
            // 続きの移動を選ぶ途中は、手番を終えられない (Core も断る、docs/decisions/0028)
            if (IsConfirming || IsFollowingUp || IsChoosingDestination) return;
            if (match.EndTurn(match.ActivePlayer) != MatchActionResult.Success) return;

            // 前の手番の選択が残ると、新しい手番の人に相手の駒の移動先や手札の選びが見えてしまうので、ここで消す
            controller.Cancel();
            if (cardController != null) cardController.Cancel();
            if (messageView != null)
            {
                // 打ち切りで試合が終わったときは次の手番がないので、手番の知らせは出さない
                if (match.IsOver) messageView.Hide();
                else messageView.Show(string.Format(TurnChangedFormat, HudState.SideLabel(match.ActivePlayer)), messageSeconds);
            }
            RefreshHighlight();
            RefreshCamera();
            RefreshEndTurnButton();
            RefreshHud();
            RefreshHand();
            RefreshResult();
        }

        /// <summary>
        /// 試合の状態が操作の外 (カードの効果など) で変わったあとに、HUD・結果・「手番を終える」ボタンを今の試合に合わせる。
        /// 体力が 0 になったときの決着を反映するために使う。撮影のプレビューも、体力を直接変えたあとにこれを呼ぶ。
        /// </summary>
        public void RefreshState()
        {
            RefreshEndTurnButton();
            RefreshHud();
            RefreshHand();
            RefreshResult();
        }

        /// <summary>
        /// 試合が終わっていれば結果を出し、そうでなければ消す。操作の結果を反映するときにだけ呼ぶ (docs/decisions/0023)。
        /// 結果を出している間は盤の操作を受け付けない (<see cref="OnSquareSelected"/>)。
        /// </summary>
        private void RefreshResult()
        {
            if (resultView == null) return;
            if (match != null && match.IsOver) resultView.Show(ResultState.From(match));
            else resultView.Hide();
        }

        /// <summary>
        /// 同じ駒の組み合わせで、初期配置から始め直す (結果の「もう一度」、Issue #82)。試合が終わっていないときは何もしない。
        /// 先攻 (白黒) は始め直すたびに乱数で決め直す (Q-06、#82 のユーザーの判断)。
        /// 表示の部品 (駒、強調表示の板、HUD、結果) は作り直さず、<see cref="StartPlacement(int, System.Random)"/> と同じく使い回す (docs/decisions/0013)。
        /// </summary>
        public void Restart()
        {
            if (match == null || !match.IsOver) return;
            // 駒の組み合わせは終えた試合のものを使う (サンプルの盤面で始めたときも同じ組み合わせになる)
            player1Kind = match.GetPlayer(PlayerSide.Player1).Piece.Kind;
            player2Kind = match.GetPlayer(PlayerSide.Player2).Piece.Kind;
            StartPlacement(currentCostForTurn);
        }

        /// <summary>
        /// 駒の選択のシーンへ戻る (結果の「駒を選び直す」、Issue #83) 試合が終わっていないときは何もしない
        /// シーンを読み直すので、駒のモデルなどの表示の部品は作り直しになる (docs/decisions/0027)
        /// </summary>
        public void ReturnToSelect()
        {
            if (match == null || !match.IsOver) return;
            SceneManager.LoadScene(selectSceneName);
        }

        /// <summary>
        /// HUD を試合の今の値に合わせる。試合がないあいだ (初期配置の間) は消す。
        /// 操作の結果を反映するときにだけ呼ぶ。同じ値なら <see cref="HudView"/> が何もしない。
        /// </summary>
        private void RefreshHud()
        {
            if (hudView == null) return;
            if (match == null) hudView.Hide();
            else hudView.Show(HudState.From(match));
        }

        /// <summary>「手番を終える」ボタンを、試合の間 (終わっていない間) だけ押せるようにする。</summary>
        private void RefreshEndTurnButton()
        {
            if (endTurnButton == null) return;
            // 続きの移動 (千鳥足の行軍の 2 回目) を選ぶ間は押せない (docs/decisions/0028)
            // 行き先を選ぶ段階も、戻るか決めるまで押せない (docs/decisions/0035)
            endTurnButton.interactable = match != null && match.IsStarted && !match.IsOver && !match.HasFollowUpMove && !IsChoosingDestination;
        }

        /// <summary>インスペクターで設定した 1 ターンのコストで、試合を始める。</summary>
        public void StartSession()
        {
            StartSession(costPerTurn);
        }

        /// <summary>
        /// 空の盤で初期配置を始める。1P、2P の順に、自分の手前の列のマスを選んで駒を1つずつ置き、
        /// 置き終えたら試合を作り、移動モードの操作 (<see cref="MoveController"/>) に移る。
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
            StartPlacement(costForTurn, null);
        }

        /// <summary>
        /// 指定のコストと乱数で初期配置を始める。先攻 (白) は配置の前にここで決めるので、置いた駒から色が付き、途中で変わらない (#104)。
        /// </summary>
        /// <param name="costForTurn">1ターンのコストの量。0 以上。</param>
        /// <param name="firstPlayerRandom">白黒の割り当てに使う乱数。null なら実行ごとに違う乱数を使う。</param>
        /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="costForTurn"/> が負のとき。</exception>
        public void StartPlacement(int costForTurn, System.Random firstPlayerRandom)
        {
            if (costForTurn < 0) throw new System.ArgumentOutOfRangeException(nameof(costForTurn), costForTurn, "コストは 0 以上。");
            GameConfig config = GameConfig.Standard;
            board = new GameBoard(config);
            currentCostForTurn = costForTurn;
            // 白黒 (先攻) は対戦を始めた時点で乱数 (Q-06) で決める。初期配置の順番 (1P→2P) とは別 (Q-08 は未決定)
            firstPlayer = TurnOrder.ChooseFirstPlayer(firstPlayerRandom ?? new System.Random());
            shuffleRandom = firstPlayerRandom;
            match = null;
            controller = null;
            cardController = null;
            placingPlayer1Piece = new Piece(player1Kind, PlayerSide.Player1, config);
            placingPlayer2Piece = new Piece(player2Kind, PlayerSide.Player2, config);
            // 置く順は 1P→2P (仮、#8)
            placement = new PlacementController(board, new[] { placingPlayer1Piece, placingPlayer2Piece });
            PrepareView();
            RefreshHighlight();
        }

        /// <summary>
        /// サンプルの盤面と、指定のコストで試合を作って始め、表示と入力に渡す。
        /// 表示の部品 (駒、強調表示の板) はここで1回だけ作り、以降の操作では作らない (docs/decisions/0013)。
        /// </summary>
        /// <param name="costForTurn">1ターンのコストの量。0 以上。</param>
        /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="costForTurn"/> が負のとき。</exception>
        public void StartSession(int costForTurn)
        {
            StartSession(costForTurn, null);
        }

        /// <summary>
        /// サンプルの盤面と、指定のコストと乱数で試合を作って始める。
        /// 先攻の割り当て (Q-06) に使う乱数を外から渡せるので、撮影 (Editor のプレビュー) では先攻を固定できる (乱数は注入する、docs/architecture.md)。
        /// </summary>
        /// <param name="costForTurn">1ターンのコストの量。0 以上。</param>
        /// <param name="firstPlayerRandom">白黒の割り当てに使う乱数。null なら実行ごとに違う乱数を使う。</param>
        public void StartSession(int costForTurn, System.Random firstPlayerRandom)
        {
            StartSession(costForTurn, firstPlayerRandom, PieceKind.Knight, PieceKind.Queen);
        }

        /// <summary>
        /// サンプルの盤面を、駒の種類を指定して作り、試合を始める (撮影のプレビューが、ポーンの手札 (千鳥足の行軍) を出すために使う)
        /// </summary>
        /// <param name="costForTurn">1ターンのコストの量。0 以上。</param>
        /// <param name="firstPlayerRandom">白黒の割り当てに使う乱数。null なら実行ごとに違う乱数を使う。</param>
        /// <param name="player1Kind">1P の駒の種類。</param>
        /// <param name="player2Kind">2P の駒の種類。</param>
        public void StartSession(int costForTurn, System.Random firstPlayerRandom, PieceKind player1Kind, PieceKind player2Kind)
        {
            // 白黒 (先攻) は試合を始める前に乱数 (Q-06) で決める (#104)
            firstPlayer = TurnOrder.ChooseFirstPlayer(firstPlayerRandom ?? new System.Random());
            shuffleRandom = firstPlayerRandom;
            GameConfig config = GameConfig.Standard;
            board = SampleBoard.Create(config, player1Kind, player2Kind, out Piece player1Piece, out Piece player2Piece);
            placement = null;
            currentCostForTurn = costForTurn;
            StartMatch(config, player1Piece, player2Piece);
            PrepareView();
        }

        /// <summary>
        /// 今の盤 (初期配置が済んだもの) と 1 ターンのコストで試合を作って始め、移動モードの状態を試合につなぐ。
        /// 作るのは試合の始めの 1 回だけで、操作のたびには作らない。
        /// </summary>
        /// <param name="config">設定。</param>
        /// <param name="player1Piece">盤上にある 1P の駒。</param>
        /// <param name="player2Piece">盤上にある 2P の駒。</param>
        /// <exception cref="System.ArgumentOutOfRangeException">1 ターンのコストが負のとき。</exception>
        private void StartMatch(GameConfig config, Piece player1Piece, Piece player2Piece)
        {
            // シャッフルの乱数 撮影のプレビューが渡したときはそれを使い、手札を毎回同じにする (docs/architecture.md)
            System.Random random = shuffleRandom ?? new System.Random();
            // 山札は仮の山札 (駒のデッキタイプと共通のカードを 3 枚ずつ、#26 のユーザーの判断)
            // 先攻 (白) は始める前に決めたものを使う (Q-06、#104)。手番は「手番を終える」ボタンで替える (#80)
            match = new Match<Card>(
                config, board, player1Piece, player2Piece,
                new DeckPile<Card>(TrialDeck.Create(player1Piece.Kind, config), random),
                new DeckPile<Card>(TrialDeck.Create(player2Piece.Kind, config), random),
                new FixedCostSupply(currentCostForTurn),
                firstPlayer);
            match.Start();
            controller = new MoveController(match);
            cardController = new CardUseController(match);
            RefreshEndTurnButton();
            RefreshHud();
            RefreshHand();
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
            if (confirmDialog != null) confirmDialog.Hide();
            // カードは手札の上限の枚数だけ最初の 1 回だけ作り、以降は使い回す (docs/decisions/0013)
            if (handView != null) handView.Build(GameConfig.Standard.HandLimit);
            RefreshEndTurnButton();
            RefreshHud();
            RefreshHand();
            RefreshResult();
            if (cameraRig != null) cameraRig.SnapTo(CameraViewKind.Oblique);
            if (boardView != null) boardView.Show(board, firstPlayer);
            if (boardInput != null) boardInput.Configure(this, board.Width, board.Height);
        }

        /// <summary>マスが選ばれたとき。初期配置か移動モードの操作に渡し (判定は Core)、結果を表示に反映する。</summary>
        /// <param name="position">選ばれたマス。</param>
        public void OnSquareSelected(BoardPosition position)
        {
            if (placement != null)
            {
                ApplyPlacement(placement.SelectSquare(position));
                return;
            }
            if (controller == null) return;
            // 結果を出している間と、確認の答えを待つ間は盤を操作させない
            if (match.IsOver || IsConfirming) return;
            // 続きの移動 (千鳥足の行軍の 2 回目) を選ぶ途中は、候補のマス以外の操作を受け付けない (docs/decisions/0028)
            if (IsFollowingUp)
            {
                if (cardController.IsDestination(position)) ApplyCardStep(cardController.SelectDestination(position));
                return;
            }
            // 行き先を選ぶ段階は、光ったマスだけ受け付けて、そこへ使う 候補以外のマスでは選びを解かない (戻るのは右クリックか「戻る」、#130、docs/decisions/0035)
            if (IsChoosingDestination)
            {
                if (cardController.IsDestination(position)) ApplyCardStep(cardController.SelectDestination(position));
                return;
            }
            // カードを選んでいるときに盤を選んだら、カードの選びを解く そのまま移動の操作に渡すので、自分の駒なら移動モードに入る
            CancelCardSelectionQuietly();
            Apply(controller.SelectSquare(position));
        }

        /// <summary>盤の外が選ばれたとき。移動モードを抜け、メッセージも消す (Cancelled のときと同じ)。</summary>
        public void OnSelectionCleared()
        {
            if (placement != null || controller == null || match.IsOver || IsConfirming || IsFollowingUp) return;
            // 行き先を選ぶ段階の右クリックは、取り消して手札の段階に戻る
            if (IsChoosingDestination)
            {
                BackFromDestination();
                return;
            }
            controller.Cancel();
            CancelCardSelectionQuietly();
            if (messageView != null) messageView.Hide();
            RefreshHighlight();
            RefreshCamera();
        }

        /// <summary>
        /// 初期配置の結果を表示に反映する。置けたら駒の表示と、次の人の置けるマスの強調表示を直す。
        /// 置けなかったときは盤が変わらないので、何も直さない。最後の駒を置いたら、配置が済んだ盤で試合を作り、移動モードに移る。
        /// </summary>
        /// <param name="result">何が起きたか。</param>
        private void ApplyPlacement(PlacementResult result)
        {
            if (result == PlacementResult.Rejected || result == PlacementResult.Ignored) return;
            if (boardView != null) boardView.Show(board, firstPlayer);
            if (result == PlacementResult.Completed)
            {
                placement = null;
                StartMatch(GameConfig.Standard, placingPlayer1Piece, placingPlayer2Piece);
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
                    if (boardView != null) boardView.Show(board, firstPlayer);
                    if (messageView != null) messageView.Hide();
                    // 移動でコストが減るので、HUD と手札 (使えるか) を直す
                    RefreshHud();
                    RefreshHand();
                    break;
                case SquareSelectionResult.InsufficientCost:
                    // 払えない行き先を選んだとき 移動モードと板はそのままで、理由だけを出す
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
            // 移動モードと、行き先を選ぶ段階 (続きの移動を選ぶ途中も) は真上、それ以外は斜め (docs/decisions/0035)
            bool topDown = controller.IsMoveMode || IsChoosingDestination || IsFollowingUp;
            cameraRig.SetView(topDown ? CameraViewKind.TopDown : CameraViewKind.Oblique);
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
                highlightView.Show(controller.SelectedPosition, controller.MoveSquares);
            }
            else if (cardController != null && cardController.DestinationPositions.Count > 0)
            {
                // 選んだ移動補助カードの行き先の候補と、千鳥足の行軍の 2 回目の候補 (#130) 候補は Core が求めたもの
                highlightView.ShowDestinations(cardController.DestinationPositions);
            }
            else if (cardController != null && cardController.RangePositions.Count > 0)
            {
                // 選んだ攻撃カードの範囲 (#26) 範囲は Core が求めたもの
                highlightView.ShowRange(cardController.RangePositions);
            }
            else
            {
                highlightView.Hide();
            }
        }

        /// <summary>使う前の確認の答えを待っているか</summary>
        private bool IsConfirming => cardController != null && cardController.IsConfirming;

        /// <summary>行き先を選ぶ段階か (カードを使うことと行き先を選ぶことは別の段階、docs/decisions/0035)</summary>
        private bool IsChoosingDestination => cardController != null && cardController.IsChoosingDestination;

        /// <summary>続きの移動 (千鳥足の行軍の 2 回目) を選ぶ途中か 途中はほかの操作を受け付けない (docs/decisions/0028)</summary>
        private bool IsFollowingUp => cardController != null && cardController.IsFollowingUp;

        /// <summary>
        /// 手札のカードを選ぶ (飛び出したカードのクリック、#22 のコメントの「使用カードの選択」) 選んでいるカードなら選びを解く
        /// 攻撃カードなら範囲を盤上に出す 撮影のプレビューも、実際の操作と同じくこれで選ぶ
        /// </summary>
        /// <param name="index">手番の人の手札の添え字</param>
        public void SelectHandCard(int index)
        {
            if (cardController == null || match.IsOver || IsConfirming || IsFollowingUp || IsChoosingDestination) return;
            // 移動モードとカードの選びは同時に持たない (盤の強調表示が 1 つだけなので)
            CancelMoveMode();
            ApplyCardStep(cardController.Toggle(index));
        }

        /// <summary>選んでいるカードを使う (「使用する」ボタン) 撮影のプレビューも、確認を出すのにこれを呼ぶ</summary>
        public void RequestCardUse()
        {
            if (cardController == null || match.IsOver) return;
            ApplyCardStep(cardController.RequestUse());
        }

        /// <summary>行き先を選ぶ段階を取り消して、手札の段階に戻る (「戻る」ボタン、#130、docs/decisions/0035) 何も使っていないので、視点も戻る</summary>
        public void BackFromDestination()
        {
            if (cardController == null || match.IsOver) return;
            ApplyCardStep(cardController.BackToSelecting());
        }

        /// <summary>続きの移動 (千鳥足の行軍の 2 回目) をせずに止める (「ここで止める」ボタン、#130)</summary>
        public void StopFollowUp()
        {
            if (cardController == null || match.IsOver) return;
            ApplyCardStep(cardController.StopFollowUp());
        }

        /// <summary>カードの選びを解く (カードの右クリック) 確認の途中は何もしない (確認の「いいえ」で閉じる)</summary>
        private void CancelCardSelection()
        {
            if (cardController == null || IsConfirming) return;
            // 行き先を選ぶ段階の右クリックは、選びを解かずに手札の段階に戻る
            if (IsChoosingDestination)
            {
                BackFromDestination();
                return;
            }
            cardController.Cancel();
            RefreshHand();
            RefreshHighlight();
        }

        /// <summary>
        /// カードのドラッグが始まったとき 持ち上げたカードを選ぶ (クリックと違い、選んでいるカードでも選びを解かない)
        /// </summary>
        /// <param name="index">手番の人の手札の添え字</param>
        private void OnCardDragStarted(int index)
        {
            if (cardController == null || match.IsOver || IsConfirming || IsFollowingUp || IsChoosingDestination) return;
            CancelMoveMode();
            ApplyCardStep(cardController.Select(index));
        }

        /// <summary>
        /// ドラッグしたカードが落とされたとき 帯より上なら使い、帯の中なら選びを解く (#26 のユーザーの判断)
        /// 行き先を選ぶカードは、使うと行き先を選ぶ段階に入る 落とした位置は行き先に使わない (#130、docs/decisions/0035)
        /// </summary>
        /// <param name="index">手番の人の手札の添え字</param>
        /// <param name="use">帯より上に落とされたか</param>
        private void OnCardDragEnded(int index, bool use)
        {
            if (cardController == null || match.IsOver || IsConfirming || IsChoosingDestination) return;
            if (use && cardController.SelectedIndex == index)
            {
                ApplyCardStep(cardController.RequestUse());
                return;
            }
            cardController.Cancel();
            RefreshHand();
            RefreshHighlight();
        }

        /// <summary>確認の答えを受けたとき 「はい」なら使い、「いいえ」なら使わずにカードを選んだままにする</summary>
        /// <param name="yes">「はい」なら true</param>
        private void OnConfirmAnswered(bool yes)
        {
            if (cardController == null) return;
            ApplyCardStep(yes ? cardController.Confirm() : cardController.Decline());
        }

        /// <summary>カードの操作の結果を表示に反映する</summary>
        /// <param name="step">何が起きたか</param>
        private void ApplyCardStep(CardUseStep step)
        {
            switch (step)
            {
                case CardUseStep.Used:
                case CardUseStep.FollowUpPending:
                    // 手札・コスト・体力・駒の位置 (移動補助カード) が変わったので、盤と HUD と結果を直す
                    if (boardView != null) boardView.Show(board, firstPlayer);
                    if (messageView != null)
                    {
                        // 続きの移動を選ぶ途中は、何を選ぶかを知らせる (#130)
                        if (step == CardUseStep.FollowUpPending) messageView.Show(FollowUpMessage, messageSeconds);
                        else messageView.Hide();
                    }
                    RefreshEndTurnButton();
                    RefreshHud();
                    RefreshResult();
                    break;
                case CardUseStep.ChoosingDestination:
                    // 行き先を選ぶ段階に入った まだ使っていない 候補は強調表示で、視点は RefreshCamera が真上にする
                    if (messageView != null) messageView.Show(CardNeedsDestinationMessage, messageSeconds);
                    break;
                case CardUseStep.NeedsConfirmation:
                    // 確認を出す場所がなければ、確認なしで使う (満タンでも使える、#21)
                    if (confirmDialog == null)
                    {
                        ApplyCardStep(cardController.Confirm());
                        return;
                    }
                    confirmDialog.Show(NoEffectConfirmMessage, OnConfirmAnswered);
                    break;
                case CardUseStep.Refused:
                    ShowRefusal(cardController.LastRefusal);
                    break;
                case CardUseStep.Selected:
                case CardUseStep.Cancelled:
                    if (messageView != null) messageView.Hide();
                    break;
            }
            RefreshHand();
            RefreshHighlight();
            RefreshEndTurnButton();
            RefreshCamera();
        }

        /// <summary>カードを使えなかった理由をメッセージで出す</summary>
        /// <param name="usability">使えなかった理由</param>
        private void ShowRefusal(CardUsability usability)
        {
            if (messageView == null) return;
            switch (usability)
            {
                case CardUsability.NotEnoughCost: messageView.Show(CardInsufficientCostMessage, messageSeconds); break;
                case CardUsability.CannotApply: messageView.Show(CardCannotApplyMessage, messageSeconds); break;
            }
        }

        /// <summary>移動モードを抜ける カードを選ぶ前に呼ぶ 視点は <see cref="ApplyCardStep"/> の最後に直す</summary>
        private void CancelMoveMode()
        {
            if (controller != null) controller.Cancel();
        }

        /// <summary>カードを選んでいれば選びを解き、手札の表示を直す 盤の操作の前に呼ぶ (強調表示はそのあとの操作が直す)</summary>
        private void CancelCardSelectionQuietly()
        {
            if (cardController == null || !cardController.HasSelection) return;
            cardController.Cancel();
            RefreshHand();
        }

        /// <summary>
        /// 手札の表示を、手番の人の今の手札と使えるかに合わせる 試合がないあいだと終わったあとは消す
        /// 操作の結果を反映するときにだけ呼ぶ (docs/decisions/0023)
        /// </summary>
        private void RefreshHand()
        {
            if (handView == null) return;
            if (match == null || cardController == null || match.IsOver)
            {
                handView.Hide();
                if (confirmDialog != null) confirmDialog.Hide();
                return;
            }
            IReadOnlyList<Card> hand = match.GetPlayer(match.ActivePlayer).Hand;
            usabilities.Clear();
            for (int i = 0; i < hand.Count; i++)
            {
                usabilities.Add(cardController.GetUsability(i));
            }
            handView.Show(hand, usabilities, cardController.SelectedIndex);
            // 続きの移動を選ぶ間だけ「ここで止める」を出す (#130)
            handView.SetFollowUp(cardController.IsFollowingUp);
            handView.SetChoosingDestination(cardController.IsChoosingDestination);
        }
    }
}
