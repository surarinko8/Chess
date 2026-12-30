using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Moves;
using Chess.Core.Pieces;
using Chess.Core.Placements;
using Chess.Core.Results;
using Chess.Core.Timings;
using Chess.Core.Turns;

namespace Chess.Core.Matches
{
    /// <summary>
    /// 1 試合の状態と、手番の操作の入口 (docs/design/game-design.md「ターンとコスト」「デッキと手札」「勝敗」、#23)。
    /// docs/decisions/0019 により、盤・両プレイヤーの状態・手番の順番をここにまとめ、移動・ドロー・カードの使用・手番の終了はすべてこのクラスのメソッドを通す。
    /// 手番でない人の操作と、試合が終わったあとの操作は断る。画面・CPU・オンラインは、操作した人 (<see cref="PlayerSide"/>) を付けて呼ぶ。
    /// <para>
    /// 盤は初期配置が済んだものを受け取る (初期配置の順番は Q-08 で未決定)。1 ターンのコストの量は未決定 (Q-03) なので <see cref="ICostSupply"/> で外から渡す。
    /// カードの使用は <see cref="CardActions.TryUseWithCost"/> に任せ、カード使用時の処理で変わったコストを払う (docs/decisions/0018、0025)
    /// 移動の行き先とコストは、駒の種類ごとの移動の規則 (<see cref="MoveRules"/>) で決まる (#89、docs/decisions/0021)。
    /// </para>
    /// <para>
    /// カードの効果が働くタイミング (<see cref="EffectTiming"/>) は、進行の決まった場所でここから呼ぶ (docs/decisions/0025)
    /// 効果を働かせる処理は <see cref="TimingRule"/> を継承したクラスに書き、ここの進行の書き方は変えない
    /// </para>
    /// </summary>
    /// <typeparam name="TCard">カードの型。<see cref="CardActions.TryUse"/> で効果を与えるため <see cref="Card"/> を継承したもの (画面では Card そのもの、テストでは仮のカード)。</typeparam>
    public sealed class Match<TCard> where TCard : Card
    {
        /// <summary>設定 (最初の手札の枚数など)。</summary>
        private readonly GameConfig _config;

        /// <summary>手番の順番とターンの数え方。</summary>
        private readonly TurnOrder _order;

        /// <summary>1P の状態。</summary>
        private readonly PlayerState<TCard> _player1;

        /// <summary>2P の状態。</summary>
        private readonly PlayerState<TCard> _player2;

        /// <summary>
        /// 払える行き先を求めるときの作業用のバッファ。<see cref="GetMovablePositions"/> がクリックのたびに一覧を作らないよう、1つだけ持って使い回す (docs/decisions/0016)。
        /// </summary>
        private readonly List<MoveOption> _moveOptionsBuffer = new List<MoveOption>();

        /// <summary>カードの効果が働くタイミングを、処理の一覧に知らせる (docs/decisions/0025)</summary>
        private readonly EffectTimings _timings;

        /// <summary>効果の部品が使う乱数 (鴉の密書が捨てるカードを選ぶ、#110) 乱数は注入する決まり (docs/architecture.md)</summary>
        private readonly Random _effectRandom;

        /// <summary>試合終了時を知らせたか 1 回だけ知らせるために覚えておく</summary>
        private bool _matchEndRaised;

        /// <summary>
        /// 続きの移動 (千鳥足の行軍の 2 回目) を選ぶ途中なら、その移動の部品 途中でなければ null (docs/decisions/0028)
        /// 途中の状態は手番の人だけが持ち、手番を終える前に必ず終わる (途中は手番を終えられない) ので、プレイヤーの状態ではなく試合が持つ
        /// </summary>
        private MoveEffect _followUpMove;

        /// <summary>続きの移動のもとになったカード 2 回目のあとにカード効果適用終了時を知らせるのに使う 途中でなければ null</summary>
        private TCard _followUpCard;

        /// <summary>
        /// 使ったカードの選ぶ段階 (古い地図・拾い物、#136) の途中なら、選ぶ部品 途中でなければ null (docs/decisions/0036)
        /// 続きの移動と同じく、途中の状態は手番の人だけが持ち、選ぶまで手番を終えられないので試合が持つ
        /// </summary>
        private CardChoiceEffect _cardChoice;

        /// <summary>選ぶ段階のもとになったカード 選んだあとにカード効果適用終了時を知らせるのに使う 途中でなければ null</summary>
        private TCard _cardChoiceCard;

        /// <summary>選ぶ候補の枚数 使ったときに数えたもの (選ぶ途中は山札も捨て札も変わらない) 途中でなければ 0</summary>
        private int _cardChoiceCount;

        /// <summary>盤。駒の位置はここだけが持つ (docs/decisions/0007)。</summary>
        public GameBoard Board { get; }

        /// <summary><see cref="Start"/> を呼んだか。</summary>
        public bool IsStarted { get; private set; }

        /// <summary>先攻 (白) のプレイヤー。作るときに乱数で決まるか、作るときに指定する。</summary>
        public PlayerSide FirstPlayer => _order.FirstPlayer;

        /// <summary>後攻 (黒) のプレイヤー。最初に 1 枚多くドローする。</summary>
        public PlayerSide SecondPlayer => _order.SecondPlayer;

        /// <summary>今の手番のプレイヤー。</summary>
        public PlayerSide ActivePlayer => _order.ActivePlayer;

        /// <summary>今のターン番号 (1 から <see cref="TurnLimit"/> まで)。両者が 1 回ずつ手番を行うと 1 進む (Q-07)。</summary>
        public int TurnNumber => _order.TurnNumber;

        /// <summary>打ち切りまでのターン数 (GameConfig.DrawTurnLimit)。</summary>
        public int TurnLimit => _order.TurnLimit;

        /// <summary>
        /// 今の勝敗。読むたびに両者の体力と打ち切りかどうかから判定する (<see cref="MatchJudge"/>)。
        /// カードの効果がどこで体力を変えても、記録し忘れずに正しい結果になるようにするため。
        /// </summary>
        public MatchResult Result => MatchJudge.Judge(_player1.Piece.Health, _player2.Piece.Health, _order.IsFinished);

        /// <summary>試合が終わったか。</summary>
        public bool IsOver => Result.IsOver;

        /// <summary>
        /// 手番の人が、続きの移動 (千鳥足の行軍の 2 回目) を選ぶ途中か (docs/decisions/0028)
        /// 途中は、2 回目の行き先を選ぶ (<see cref="TryFollowUpMove"/>) か止める (<see cref="StopFollowUpMove"/>) まで、ほかの操作はできない (ユーザーの判断)
        /// </summary>
        public bool HasFollowUpMove => _followUpMove != null;

        /// <summary>続きの移動のもとになったカード 画面が何を選んでいるかを見せるのに使う 途中でなければ null</summary>
        public TCard FollowUpMoveCard => _followUpCard;

        /// <summary>
        /// 手番の人が、使ったカードの選ぶ段階 (古い地図・拾い物、#136) の途中か (ユーザーの判断、docs/decisions/0036)
        /// 途中は、手札に加えるカードを選ぶ (<see cref="TryChooseCard"/>) まで、ほかの操作はできない 選ばずに止める操作はない
        /// </summary>
        public bool HasCardChoice => _cardChoice != null;

        /// <summary>選ぶ段階のもとになったカード 画面が何を選んでいるかを見せるのに使う 途中でなければ null</summary>
        public TCard CardChoiceCard => _cardChoiceCard;

        /// <summary>
        /// 選ぶ段階で、手札に加えなかった候補の並びも選ぶか (古い地図は true、拾い物は false) 途中でなければ false
        /// true のときは <see cref="TryChooseCard"/> に戻す順も渡す
        /// </summary>
        public bool CardChoiceReordersRest => _cardChoice != null && _cardChoice.ReordersRest;

        /// <summary>
        /// 試合を作る。先攻後攻はここで乱数で決まる (Q-06)。手札を配って手番を始めるのは <see cref="Start"/>。
        /// </summary>
        /// <param name="config">設定。打ち切りのターン数、最初の手札の枚数、ドローの決まりを使う。</param>
        /// <param name="board">初期配置が済んだ盤。</param>
        /// <param name="player1Piece">1P の駒。盤上にあり、持ち主が 1P であること。</param>
        /// <param name="player2Piece">2P の駒。盤上にあり、持ち主が 2P であること。</param>
        /// <param name="player1Deck">1P の山札。<see cref="Start"/> でシャッフルする。</param>
        /// <param name="player2Deck">2P の山札。<see cref="Start"/> でシャッフルする。</param>
        /// <param name="costSupply">1 ターンのコストの量の決め方 (Q-03)。両者で共通。</param>
        /// <param name="random">白黒の割り当てに使う乱数 (テストではシード固定)。</param>
        /// <param name="extraRules">既定の処理のあとに並べるタイミングの処理 (テストなど、docs/decisions/0025) なければ null</param>
        /// <param name="effectRandom">効果の部品が使う乱数 (鴉の密書など、#110) null なら <paramref name="random"/> を使う</param>
        /// <exception cref="ArgumentNullException"><paramref name="extraRules"/> と <paramref name="effectRandom"/> 以外の引数のいずれかが null のとき</exception>
        /// <exception cref="ArgumentException">駒の持ち主が違う、または駒が盤上にないとき。<paramref name="extraRules"/> が null を含むとき</exception>
        public Match(GameConfig config, GameBoard board, Piece player1Piece, Piece player2Piece,
            DeckPile<TCard> player1Deck, DeckPile<TCard> player2Deck, ICostSupply costSupply, Random random,
            IEnumerable<TimingRule> extraRules = null, Random effectRandom = null)
            : this(config, board, player1Piece, player2Piece, player1Deck, player2Deck, costSupply, CreateRandomOrder(config, random), extraRules,
                effectRandom ?? random)
        {
        }

        /// <summary>
        /// 先攻を指定して試合を作る。手札を配って手番を始めるのは <see cref="Start"/>。
        /// 先攻を乱数で決めず、呼び出し側が決めるときに使う (白黒の割り当てを画面で行うまでの画面の仮の試合、
        /// オンラインで決めた先攻を両者で合わせるとき、テストなど)。
        /// </summary>
        /// <param name="config">設定。打ち切りのターン数、最初の手札の枚数、ドローの決まりを使う。</param>
        /// <param name="board">初期配置が済んだ盤。</param>
        /// <param name="player1Piece">1P の駒。盤上にあり、持ち主が 1P であること。</param>
        /// <param name="player2Piece">2P の駒。盤上にあり、持ち主が 2P であること。</param>
        /// <param name="player1Deck">1P の山札。<see cref="Start"/> でシャッフルする。</param>
        /// <param name="player2Deck">2P の山札。<see cref="Start"/> でシャッフルする。</param>
        /// <param name="costSupply">1 ターンのコストの量の決め方 (Q-03)。両者で共通。</param>
        /// <param name="firstPlayer">先攻 (白) のプレイヤー。</param>
        /// <param name="extraRules">既定の処理のあとに並べるタイミングの処理 (テストなど、docs/decisions/0025) なければ null</param>
        /// <param name="effectRandom">
        /// 効果の部品が使う乱数 (鴉の密書など、#110 テストでは固定する) null なら実行ごとに違う乱数を作る
        /// (この作り方は先攻を乱数で決めないので、受け取る乱数がほかにない)
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="extraRules"/> と <paramref name="effectRandom"/> 以外の引数のいずれかが null のとき</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="firstPlayer"/> が定義されていない値のとき。</exception>
        /// <exception cref="ArgumentException">駒の持ち主が違う、または駒が盤上にないとき。<paramref name="extraRules"/> が null を含むとき</exception>
        public Match(GameConfig config, GameBoard board, Piece player1Piece, Piece player2Piece,
            DeckPile<TCard> player1Deck, DeckPile<TCard> player2Deck, ICostSupply costSupply, PlayerSide firstPlayer,
            IEnumerable<TimingRule> extraRules = null, Random effectRandom = null)
            : this(config, board, player1Piece, player2Piece, player1Deck, player2Deck, costSupply, CreateFixedOrder(config, firstPlayer), extraRules,
                effectRandom ?? new Random())
        {
        }

        /// <summary>手番の順番を受け取って試合を作る。公開の 2 つの作り方の共通部分。</summary>
        /// <param name="config">設定。</param>
        /// <param name="board">初期配置が済んだ盤。</param>
        /// <param name="player1Piece">1P の駒。</param>
        /// <param name="player2Piece">2P の駒。</param>
        /// <param name="player1Deck">1P の山札。</param>
        /// <param name="player2Deck">2P の山札。</param>
        /// <param name="costSupply">1 ターンのコストの量の決め方。</param>
        /// <param name="order">手番の順番。</param>
        /// <param name="extraRules">既定の処理のあとに並べるタイミングの処理 なければ null</param>
        /// <param name="effectRandom">効果の部品が使う乱数</param>
        /// <exception cref="ArgumentNullException"><paramref name="extraRules"/> 以外の引数のいずれかが null のとき。</exception>
        /// <exception cref="ArgumentException">駒の持ち主が違う、または駒が盤上にないとき。<paramref name="extraRules"/> が null を含むとき</exception>
        private Match(GameConfig config, GameBoard board, Piece player1Piece, Piece player2Piece,
            DeckPile<TCard> player1Deck, DeckPile<TCard> player2Deck, ICostSupply costSupply, TurnOrder order,
            IEnumerable<TimingRule> extraRules, Random effectRandom)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            Board = board ?? throw new ArgumentNullException(nameof(board));
            if (player1Deck == null) throw new ArgumentNullException(nameof(player1Deck));
            if (player2Deck == null) throw new ArgumentNullException(nameof(player2Deck));
            if (costSupply == null) throw new ArgumentNullException(nameof(costSupply));
            _effectRandom = effectRandom ?? throw new ArgumentNullException(nameof(effectRandom));
            RequirePiece(board, player1Piece, PlayerSide.Player1, nameof(player1Piece));
            RequirePiece(board, player2Piece, PlayerSide.Player2, nameof(player2Piece));

            _player1 = CreatePlayer(PlayerSide.Player1, player1Piece, player1Deck, costSupply);
            _player2 = CreatePlayer(PlayerSide.Player2, player2Piece, player2Deck, costSupply);
            _order = order;
            _timings = new EffectTimings(board, _player1, _player2, extraRules);
            // 両者の状態は効果で引くときと次のドローのコストの問い合わせでタイミングを呼ぶので、タイミングを作ってからつなぐ
            _player1.Timings = _timings;
            _player2.Timings = _timings;
        }

        /// <summary>白黒を乱数で割り当てた手番の順番を作る (Q-06)。コンストラクターの連結で引数の確認より先に呼ばれるので、ここでも null を確かめる。</summary>
        /// <param name="config">設定。打ち切りのターン数を使う。</param>
        /// <param name="random">白黒の割り当てに使う乱数。</param>
        /// <returns>手番の順番。</returns>
        /// <exception cref="ArgumentNullException">引数が null のとき。</exception>
        private static TurnOrder CreateRandomOrder(GameConfig config, Random random)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            return TurnOrder.CreateRandom(random, config.DrawTurnLimit);
        }

        /// <summary>先攻を指定した手番の順番を作る。コンストラクターの連結で引数の確認より先に呼ばれるので、ここでも null を確かめる。</summary>
        /// <param name="config">設定。打ち切りのターン数を使う。</param>
        /// <param name="firstPlayer">先攻のプレイヤー。</param>
        /// <returns>手番の順番。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="config"/> が null のとき。</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="firstPlayer"/> が定義されていない値のとき。</exception>
        private static TurnOrder CreateFixedOrder(GameConfig config, PlayerSide firstPlayer)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            return new TurnOrder(firstPlayer, config.DrawTurnLimit);
        }

        /// <summary>プレイヤーの状態を返す。</summary>
        /// <param name="side">どちらのプレイヤーか。</param>
        /// <returns>そのプレイヤーの状態。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="side"/> が定義されていない値のとき。</exception>
        public PlayerState<TCard> GetPlayer(PlayerSide side)
        {
            switch (side)
            {
                case PlayerSide.Player1: return _player1;
                case PlayerSide.Player2: return _player2;
                default: throw new ArgumentOutOfRangeException(nameof(side), side, "定義されていないプレイヤー。");
            }
        }

        /// <summary>
        /// 盤に置かれたもの (罠) のうち、見る人に見えるものを置いた順に呼び出し側のバッファに書く (#134、docs/decisions/0033)
        /// 自分の置いたものはすべて、相手の置いたものは相手から見える罠と角灯で見えるようにした罠だけが出る 相手の見えない罠はここからは読めない (ユーザーの判断)
        /// 画面は見る人 (その画面を見ているプレイヤー) を付けて呼び、表示を直すたびに呼べるよう一覧は呼び出し側が持って使い回す (docs/decisions/0016 と同じ形)
        /// </summary>
        /// <param name="viewer">見る人</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException"><paramref name="results"/> が null のとき</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="viewer"/> が定義されていない値のとき</exception>
        public void GetPlacedObjects(PlayerSide viewer, List<PlacedObjectView> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            if (viewer != PlayerSide.Player1 && viewer != PlayerSide.Player2)
            {
                throw new ArgumentOutOfRangeException(nameof(viewer), viewer, "定義されていないプレイヤー");
            }
            _timings.Placements.GetVisible(viewer, results);
        }

        /// <summary>
        /// 試合を始める。両者の山札をシャッフルし、先攻に最初の手札 (GameConfig.InitialHandSize 枚)、
        /// 後攻にそれより 1 枚多く配ってから (Q-06、後攻のハンデ)、先攻の 1 ターン目の手番を始める。
        /// 手札を配ったあとに試合開始時を知らせ、そのあと先攻のターン開始時を知らせる 配るときはドロー時を知らせない (docs/decisions/0025)
        /// </summary>
        /// <exception cref="InvalidOperationException">既に始めているとき。</exception>
        public void Start()
        {
            if (IsStarted)
            {
                throw new InvalidOperationException("試合は既に始まっている。");
            }
            IsStarted = true;
            var first = GetPlayer(FirstPlayer);
            var second = GetPlayer(SecondPlayer);
            first.Deck.Shuffle();
            second.Deck.Shuffle();
            first.Cards.DrawFree(_config.InitialHandSize);
            second.Cards.DrawFree(_config.InitialHandSize + 1);
            _timings.RaiseMatchStart(first, second);
            BeginTurn(first);
            RaiseMatchEndIfOver();
        }

        /// <summary>
        /// 手番の人の駒を行き先へ動かし、その移動のコスト (駒の種類ごとの規則で決まる) を払う (#89)。
        /// 1 回の手番の中で、コストがある限り何回でも呼べる。
        /// 払う前に移動開始時を知らせてコストを決め、動かすときに入ったマスごとに移動中、最後に移動終了時を知らせる (docs/decisions/0025)
        /// </summary>
        /// <param name="actor">操作した人。</param>
        /// <param name="destination">行き先のマス。</param>
        /// <returns>
        /// 結果。成功以外では盤もコストも変わらない。行き先がその駒の動ける範囲にない (盤の外・駒のいるマス・途中を駒に遮られたマスを含む) ときと、
        /// 移動開始時の処理が断ったときは <see cref="MatchActionResult.CannotMove"/>、行けるがコストが足りないときは <see cref="MatchActionResult.NotEnoughCost"/>。
        /// </returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき。</exception>
        public MatchActionResult TryMoveTo(PlayerSide actor, BoardPosition destination)
        {
            var refusal = CheckAction(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            var player = GetPlayer(actor);
            // 行き先ごとにコストが違うので、行けるかを先に調べてから、そのコストを払えるかを見る。
            if (!MoveRules.For(player.Piece.Kind).TryGetMoveCost(Board, player.Piece, destination, out var baseCost))
            {
                return MatchActionResult.CannotMove;
            }
            // 操作した人の駒は盤上にあることを作るときに確かめていて、盤から取り除く操作はないので、位置は必ず引ける
            Board.TryGetPosition(player.Piece, out var from);
            // 移動開始時の処理は払う前にコストを変えたり移動を断ったりする (docs/decisions/0025)
            if (!_timings.TryGetMoveCost(player, player.Piece, from, destination, MoveKind.Normal, baseCost, out var moveCost))
            {
                return MatchActionResult.CannotMove;
            }
            if (!player.Cost.TryPay(moveCost))
            {
                return MatchActionResult.NotEnoughCost;
            }
            _timings.MovePiece(player, player.Piece, destination, MoveKind.Normal, false, moveCost);
            RaiseMatchEndIfOver();
            return MatchActionResult.Success;
        }

        /// <summary>
        /// 手番の人の駒を指定の向きに 1 マス動かし、その移動のコストを払う。今の位置から 1 マス先への <see cref="TryMoveTo"/> と同じで、
        /// その駒の規則で 1 マス先へ行けなければ (ナイトやビショップの上下左右など) <see cref="MatchActionResult.CannotMove"/> になる (#89)。
        /// </summary>
        /// <param name="actor">操作した人。</param>
        /// <param name="direction">進む向き。</param>
        /// <returns>結果。成功以外では盤もコストも変わらない。</returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき。</exception>
        public MatchActionResult TryMove(PlayerSide actor, Direction direction)
        {
            // 断る理由は TryMoveTo でも調べるが、手番でない人 (定義されていない値も含む) の駒の位置を引く前に断るため、先にも調べる。
            var refusal = CheckAction(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            // 操作した人の駒は試合を作るときに盤上にあることを確かめていて、盤から取り除く操作はないので、位置は必ず引ける。
            Board.TryGetPosition(GetPlayer(actor).Piece, out var from);
            return TryMoveTo(actor, from.Step(direction));
        }

        /// <summary>
        /// 手番の人の駒が 1 回の移動で行けるマスとコストの一覧を、呼び出し側のバッファに書く (docs/decisions/0016)。
        /// コストが足りない行き先も含める (画面が、払えないマスを見分けて見せられるように。#91)。試合の前後は空にする。
        /// 並びは駒の種類の規則の一覧 (<see cref="IMoveRule.GetMoveOptions"/>) と同じ。
        /// コストは移動開始時の処理で変わったあとの値で、処理が断る行き先は含めない (docs/decisions/0025)
        /// </summary>
        /// <param name="results">結果の書き込み先。最初に空にしてから書く。</param>
        /// <exception cref="ArgumentNullException"><paramref name="results"/> が null のとき。</exception>
        public void GetMoveOptions(List<MoveOption> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            // 続きの移動や選ぶ段階の途中は通常の移動ができないので、行けるマスもない (docs/decisions/0028、0036)
            if (!IsStarted || IsOver || HasFollowUpMove || HasCardChoice)
            {
                results.Clear();
                return;
            }
            var player = GetPlayer(ActivePlayer);
            MoveRules.For(player.Piece.Kind).GetMoveOptions(Board, player.Piece, results);
            Board.TryGetPosition(player.Piece, out var from);
            // 移動開始時の処理を行き先ごとに通し、断られたものを前から詰めて取り除く RemoveAll は条件の委譲を作るので、クリックのたびに呼ばれても生成しないよう手で詰める
            int kept = 0;
            for (int i = 0; i < results.Count; i++)
            {
                var option = results[i];
                if (_timings.TryGetMoveCost(player, player.Piece, from, option.Destination, MoveKind.Normal, option.Cost, out var cost))
                {
                    results[kept++] = new MoveOption(option.Destination, cost);
                }
            }
            results.RemoveRange(kept, results.Count - kept);
        }

        /// <summary>
        /// 手番の人の駒が今動けるマス (1 回の移動で行けて、コストの残りで払えるもの) を、呼び出し側のバッファに書く (docs/decisions/0016)。
        /// 試合の前後と、どの行き先にもコストが足りないときは空にする。並びは <see cref="GetMoveOptions"/> から払えないものを飛ばしたもの。
        /// </summary>
        /// <param name="results">結果の書き込み先。最初に空にしてから書く。</param>
        /// <exception cref="ArgumentNullException"><paramref name="results"/> が null のとき。</exception>
        public void GetMovablePositions(List<BoardPosition> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            results.Clear();
            if (!IsStarted || IsOver)
            {
                return;
            }
            var player = GetPlayer(ActivePlayer);
            // 移動開始時の処理で変わったコストで払えるかを見るため、規則の一覧ではなく GetMoveOptions を通す (docs/decisions/0025)
            GetMoveOptions(_moveOptionsBuffer);
            for (int i = 0; i < _moveOptionsBuffer.Count; i++)
            {
                if (player.Cost.CanPay(_moveOptionsBuffer[i].Cost))
                {
                    results.Add(_moveOptionsBuffer[i].Destination);
                }
            }
            // 作業用なので、次に呼ぶまで古い一覧を残さない
            _moveOptionsBuffer.Clear();
        }

        /// <summary>
        /// 手番の人がコストを払って 1 枚引く (1 枚目と 2 枚目以降でコストが違う)。
        /// 引けるときだけ、払う前にドロー時を知らせてコストを決める (docs/decisions/0025)
        /// </summary>
        /// <param name="actor">操作した人。</param>
        /// <returns>結果。成功以外では山札・手札・コストは変わらない。</returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき。ドローの結果 (DrawResult) が対応していない値のとき。</exception>
        public MatchActionResult TryDraw(PlayerSide actor)
        {
            var refusal = CheckAction(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            var player = GetPlayer(actor);
            var drawResult = player.Cards.CheckDraw();
            if (drawResult == DrawResult.Success)
            {
                var cost = _timings.RaiseDraw(player, DrawKind.Normal, player.Cards.NextDrawCost());
                drawResult = player.Cards.TryDraw(cost);
            }
            switch (drawResult)
            {
                case DrawResult.Success: return MatchActionResult.Success;
                case DrawResult.HandFull: return MatchActionResult.HandFull;
                case DrawResult.NoCards: return MatchActionResult.NoCards;
                case DrawResult.NotEnoughCost: return MatchActionResult.NotEnoughCost;
                default:
                    // DrawResult に値が増えたとき、黙って別の理由にすり替えないよう、対応を足すまで例外にする。
                    throw new InvalidOperationException("対応していないドローの結果: " + drawResult);
            }
        }

        /// <summary>
        /// 手番の人が手札のカードを使う。コストを払って捨て札に置き、手番の人の駒と盤を場面にして効果を与える
        /// (順番と、失敗したときに何も変えないことは <see cref="CardActions.TryUse"/> に従う。docs/decisions/0018)。
        /// 効果はカードの部品の並びを順に実行して与え、場面には使った人と相手の状態も入る (docs/decisions/0024)
        /// 払う前にカード使用時を知らせてコストを決め、効果を与え終えたらカード効果適用終了時を知らせる (docs/decisions/0025)
        /// </summary>
        /// <param name="actor">操作した人。</param>
        /// <param name="card">使うカード。操作した人の手札にあること。</param>
        /// <returns>
        /// 結果 成功以外では手札・捨て札・コストは変わらず、効果も与えない カード使用時の処理が断ったときは <see cref="MatchActionResult.CannotApply"/>
        /// 行き先を選んで使うカード (<see cref="Card.UsesDestination"/>、移動補助カード) は、行き先を付ける <see cref="TryUseCard(PlayerSide, TCard, BoardPosition)"/> で使う こちらで使うと <see cref="MatchActionResult.CannotApply"/>
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="card"/> が null のとき。</exception>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき。カードの使用の結果 (PlayResult) が対応していない値のとき。</exception>
        public MatchActionResult TryUseCard(PlayerSide actor, TCard card)
        {
            return UseCard(actor, card, null);
        }

        /// <summary>
        /// 手番の人が、行き先を選んで手札のカードを使う (移動補助カード、docs/decisions/0024 の 3-A、#109)
        /// 行き先は、カードが出す候補のマス (<see cref="GetCardDestinations"/>) から選ぶ 候補にないマスなら使えない
        /// 順番と失敗したときに何も変えないことは <see cref="TryUseCard(PlayerSide, TCard)"/> と同じ カードの移動は通常の移動のコストを払わない (カードのコストだけ)
        /// </summary>
        /// <param name="actor">操作した人</param>
        /// <param name="card">使うカード 操作した人の手札にあること</param>
        /// <param name="destination">行き先のマス</param>
        /// <returns>
        /// 結果 成功以外では手札・捨て札・コスト・駒は変わらず、効果も与えない
        /// 行き先が候補にないとき、カード使用時の処理が断ったとき、行き先を選ばないカードのときは <see cref="MatchActionResult.CannotApply"/>
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="card"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき カードの使用の結果 (PlayResult) が対応していない値のとき</exception>
        public MatchActionResult TryUseCard(PlayerSide actor, TCard card, BoardPosition destination)
        {
            return UseCard(actor, card, destination);
        }

        /// <summary>
        /// 手番の人がカードを使うときの行き先の候補のマスを、呼び出し側のバッファに書く (docs/decisions/0024 の 3-A、#109)
        /// 画面はこのマスを光らせ、選ばれたマスを <see cref="TryUseCard(PlayerSide, TCard, BoardPosition)"/> に渡す
        /// 移動開始時の処理が断る行き先は含めない (docs/decisions/0025) 行き先を選ばないカード、試合の前後、続きの移動を選ぶ途中は空にする
        /// 手札にあるか・コストが足りるか・1 回の手番に 1 枚だけかは見ない (使えるかは使うときに決まる)
        /// </summary>
        /// <param name="card">調べるカード</param>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        public void GetCardDestinations(TCard card, List<BoardPosition> results)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            if (results == null) throw new ArgumentNullException(nameof(results));
            // 続きの移動や選ぶ段階の途中はカードを使えないので、候補も出さない (docs/decisions/0028、0036)
            if (!IsStarted || IsOver || HasFollowUpMove || HasCardChoice || !card.UsesDestination)
            {
                results.Clear();
                return;
            }
            // 場面は問い合わせのたびに 1 つ作る カードを選んだときに 1 回呼ぶもので、毎フレームではないので docs/decisions/0012 の範囲内
            // 移動開始時の処理が断る行き先を除けるよう、使うときと同じくタイミングにつなぐ
            card.GetDestinations(CreateCardContext(card, null), results);
        }

        /// <summary>
        /// 手番の人がカードを今使えるかを、使わずに確かめる 状態は変えない (#26)
        /// 画面が使えないカードを暗く出し、「使用する」を押せなくするのに使う 確かめる順番と結果は <see cref="TryUseCard(PlayerSide, TCard)"/> と同じ
        /// (カード使用時の処理で変わったコストで比べる、docs/decisions/0025)
        /// 行き先を選んで使うカード (<see cref="Card.UsesDestination"/>) は、候補が 1 つでもあれば使えるとみなす (行き先の有無は見ない)
        /// </summary>
        /// <param name="actor">操作する人</param>
        /// <param name="card">使うカード</param>
        /// <returns>使えれば <see cref="MatchActionResult.Success"/>、使えなければ <see cref="TryUseCard(PlayerSide, TCard)"/> が返すのと同じ理由</returns>
        /// <exception cref="ArgumentNullException"><paramref name="card"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき</exception>
        public MatchActionResult CheckUseCard(PlayerSide actor, TCard card)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            var refusal = CheckAction(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            var player = GetPlayer(actor);
            // 使うとき (UseCard、CardActions.TryUseWithCost、PlayerCards.TryPlay) と同じ順に確かめ、同じ理由を返す
            if (!_timings.TryGetCardCost(player, card, out var cost))
            {
                return MatchActionResult.CannotApply;
            }
            if (!card.CanApply(CreateCardContext(card, null)))
            {
                return MatchActionResult.CannotApply;
            }
            if (!ContainsCard(player.Hand, card))
            {
                return MatchActionResult.NotInHand;
            }
            return player.Cost.CanPay(cost) ? MatchActionResult.Success : MatchActionResult.NotEnoughCost;
        }

        /// <summary>
        /// 手番の人がカードを使うときの場面を、問い合わせのために作る 状態は変えない (#26、docs/decisions/0024 の「画面が問い合わせ用の場面を作る口」)
        /// 画面は、攻撃の範囲 (<see cref="AttackRange.GetPositions"/>) と満タンの回復 (<see cref="HealCard.HasNoEffect"/>) をこの場面で問い合わせる
        /// 場面を通して効果を与える操作 (ダメージ・回復・移動、internal) は Core の外から呼べない
        /// ただし場面の盤と駒 (Board、User) は試合のものそのもので、Match から見えるものと同じ (変えるときは試合の操作を通す約束、docs/decisions/0019)
        /// </summary>
        /// <param name="card">調べるカード</param>
        /// <returns>手番の人と相手の状態・盤を持つ場面 行き先はない</returns>
        /// <exception cref="ArgumentNullException"><paramref name="card"/> が null のとき</exception>
        public CardContext CreateCardQueryContext(TCard card)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            // カードを選んだときに 1 回作るもので、毎フレームではないので docs/decisions/0012 の範囲内
            return CreateCardContext(card, null);
        }

        /// <summary>手札にカードがあるかを返す 同じカードは同じインスタンスなので参照で比べる (docs/decisions/0018)</summary>
        /// <param name="hand">手札</param>
        /// <param name="card">探すカード</param>
        /// <returns>あれば true</returns>
        private static bool ContainsCard(IReadOnlyList<TCard> hand, TCard card)
        {
            for (var i = 0; i < hand.Count; i++)
            {
                if (ReferenceEquals(hand[i], card))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 続きの移動 (千鳥足の行軍の 2 回目) の行き先の候補を、呼び出し側のバッファに書く (docs/decisions/0028)
        /// 候補は今の盤 (1 回目のあとの位置) から出し、移動開始時の処理が断る行き先は含めない 続きの移動を選ぶ途中でなければ空にする
        /// </summary>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException"><paramref name="results"/> が null のとき</exception>
        public void GetFollowUpMoveDestinations(List<BoardPosition> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            if (!IsStarted || IsOver || !HasFollowUpMove)
            {
                results.Clear();
                return;
            }
            _followUpMove.GetDestinations(CreateCardContext(_followUpCard, null), results);
        }

        /// <summary>
        /// 続きの移動 (千鳥足の行軍の 2 回目) の行き先を選び、手番の人の駒を動かす (docs/decisions/0028)
        /// コストは払わない (カードのコストは使ったときに払っている) 動かしたら続きの移動は終わり、カード効果適用終了時を知らせる
        /// </summary>
        /// <param name="actor">操作した人</param>
        /// <param name="destination">2 回目の行き先 <see cref="GetFollowUpMoveDestinations"/> の候補から選ぶ</param>
        /// <returns>
        /// 結果 成功以外では駒は動かず、続きの移動を選ぶ途中のまま 候補にない行き先は <see cref="MatchActionResult.CannotMove"/>、
        /// 途中でなければ <see cref="MatchActionResult.NoFollowUpMove"/>
        /// </returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき</exception>
        public MatchActionResult TryFollowUpMove(PlayerSide actor, BoardPosition destination)
        {
            var refusal = CheckActor(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            if (!HasFollowUpMove)
            {
                return MatchActionResult.NoFollowUpMove;
            }
            // 行き先の確かめと動かし方は 1 回目と同じ移動の部品に任せる (候補の形と移動開始時の断りを見て、カードの移動として動かす)
            var context = CreateCardContext(_followUpCard, destination);
            if (!_followUpMove.CanApply(context))
            {
                return MatchActionResult.CannotMove;
            }
            _followUpMove.Apply(context);
            FinishFollowUpMove();
            return MatchActionResult.Success;
        }

        /// <summary>
        /// 続きの移動 (千鳥足の行軍の 2 回目) をせずに止める (「ここで止める」、docs/decisions/0028) カード効果適用終了時を知らせる
        /// </summary>
        /// <param name="actor">操作した人</param>
        /// <returns>結果 途中でなければ <see cref="MatchActionResult.NoFollowUpMove"/></returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき</exception>
        public MatchActionResult StopFollowUpMove(PlayerSide actor)
        {
            var refusal = CheckActor(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            if (!HasFollowUpMove)
            {
                return MatchActionResult.NoFollowUpMove;
            }
            FinishFollowUpMove();
            return MatchActionResult.Success;
        }

        /// <summary>続きの移動を終え、もとのカードのカード効果適用終了時を知らせる 2 回目で勝敗が決まったときは試合終了時も知らせる</summary>
        private void FinishFollowUpMove()
        {
            var card = _followUpCard;
            // 知らせる処理から試合を読んでも途中に見えないよう、先に途中の状態を消す
            _followUpMove = null;
            _followUpCard = null;
            _timings.RaiseCardEffectEnd(GetPlayer(ActivePlayer), card);
            RaiseMatchEndIfOver();
        }

        /// <summary>
        /// 選ぶ段階 (古い地図・拾い物、#136) の候補のカードを、呼び出し側のバッファに書く (docs/decisions/0036) 状態は変えない
        /// 古い地図はデッキの上から順 (先頭が一番上)、拾い物は捨て札の順 (先頭が一番前に捨てたもの、使った拾い物自身は含めない)
        /// 選ぶ段階の途中でなければ空にする
        /// </summary>
        /// <param name="results">結果の書き込み先 最初に空にしてから書く</param>
        /// <exception cref="ArgumentNullException"><paramref name="results"/> が null のとき</exception>
        public void GetCardChoiceCandidates(List<TCard> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            results.Clear();
            if (!IsStarted || IsOver || !HasCardChoice)
            {
                return;
            }
            var player = GetPlayer(ActivePlayer);
            for (var i = 0; i < _cardChoiceCount; i++)
            {
                // 候補は山札か捨て札にある手札の型のカードなので、そのまま手札の型に戻せる
                results.Add((TCard)_cardChoice.GetCandidate(player, i));
            }
        }

        /// <summary>
        /// 選ぶ段階 (古い地図・拾い物、#136) で、手札に加えるカードを選ぶ (docs/decisions/0036) 選んだら選ぶ段階は終わり、カード効果適用終了時を知らせる
        /// コストは払わない (カードのコストは使ったときに払っている) 加えるのは「引く」ではないので、ドロー時は通らず、ドローの回数にも数えない
        /// </summary>
        /// <param name="actor">操作した人</param>
        /// <param name="pick">手札に加える候補の位置 (<see cref="GetCardChoiceCandidates"/> の添え字)</param>
        /// <param name="returnOrder">
        /// <see cref="CardChoiceReordersRest"/> が true のとき (古い地図)、手札に加えなかった候補の位置を、戻したあとのデッキの上から順に並べたもの pick を除いた位置をちょうど 1 回ずつ含む
        /// 候補が 1 枚 (残りがない) なら null も空の一覧と同じに受ける 候補が 2 枚以上で null なら正しくない選び方
        /// false のとき (拾い物) は null か空
        /// </param>
        /// <returns>
        /// 結果 成功以外では手札・山札・捨て札は変わらず、選ぶ途中のまま 選び方が正しくなければ <see cref="MatchActionResult.CannotApply"/>、
        /// 途中でなければ <see cref="MatchActionResult.NoCardChoice"/>
        /// </returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき 手札が上限で加えられなかったとき (起きてはいけない状態)</exception>
        public MatchActionResult TryChooseCard(PlayerSide actor, int pick, IReadOnlyList<int> returnOrder = null)
        {
            var refusal = CheckActor(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            if (!HasCardChoice)
            {
                return MatchActionResult.NoCardChoice;
            }
            if (!_cardChoice.IsValidChoice(_cardChoiceCount, pick, returnOrder))
            {
                return MatchActionResult.CannotApply;
            }
            var player = GetPlayer(actor);
            // 使ったカードを先に捨て札に置いてから選ぶ段階に入り、選ぶ途中はほかの操作ができないので、手札は上限より少ないはず
            // 加えられなかったら試合の状態が崩れているので、黙って続けずに止める
            if (!_cardChoice.Take(player, _cardChoiceCount, pick, returnOrder))
            {
                throw new InvalidOperationException("選ぶ段階で手札が上限になっていて、選んだカードを手札に加えられない");
            }
            var card = _cardChoiceCard;
            // 知らせる処理から試合を読んでも途中に見えないよう、先に途中の状態を消す
            _cardChoice = null;
            _cardChoiceCard = null;
            _cardChoiceCount = 0;
            _timings.RaiseCardEffectEnd(player, card);
            RaiseMatchEndIfOver();
            return MatchActionResult.Success;
        }

        /// <summary>
        /// 手番の人がカードを使う場面を、試合のタイミングにつないで作る
        /// 効果の部品が使った人と相手の手札・山札・コストに触れられるよう、両者の状態を入れる (docs/decisions/0024)
        /// 部品のダメージと回復と移動がタイミングを通るよう、タイミングにつなぐ (docs/decisions/0025)
        /// </summary>
        /// <param name="card">使うカード</param>
        /// <param name="destination">選んだ行き先 選ばないときは null</param>
        /// <returns>場面</returns>
        private CardContext CreateCardContext(TCard card, BoardPosition? destination)
        {
            return new CardContext(card, GetPlayer(ActivePlayer), GetPlayer(ActivePlayer.Opponent()), Board, destination, _timings, _effectRandom);
        }

        /// <summary>カードを使う 2 つの使い方の共通部分</summary>
        /// <param name="actor">操作した人</param>
        /// <param name="card">使うカード</param>
        /// <param name="destination">選んだ行き先 選ばないときは null</param>
        /// <returns>結果</returns>
        /// <exception cref="ArgumentNullException"><paramref name="card"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき カードの使用の結果が対応していない値のとき</exception>
        private MatchActionResult UseCard(PlayerSide actor, TCard card, BoardPosition? destination)
        {
            // null は呼び出し側の誤りなので、手番かどうかに関係なく止める
            if (card == null) throw new ArgumentNullException(nameof(card));
            var refusal = CheckAction(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            var player = GetPlayer(actor);
            // 断る理由を調べたあとなので、操作した人は手番の人
            var context = CreateCardContext(card, destination);
            if (!_timings.TryGetCardCost(player, card, out var cost))
            {
                return MatchActionResult.CannotApply;
            }
            var playResult = CardActions.TryUseWithCost(player.Cards, card, context, cost);
            switch (playResult)
            {
                case PlayResult.Success:
                    // 続きの移動の記録があり 2 回目の候補があれば、2 回目を選ぶ途中にする (docs/decisions/0028)
                    // 2 回目もカードの効果なので、カード効果適用終了時は 2 回目を選ぶか止めたあとに知らせる
                    if (context.FollowUpMove != null && !IsOver && context.FollowUpMove.CanApply(CreateCardContext(card, null)))
                    {
                        _followUpMove = context.FollowUpMove;
                        _followUpCard = card;
                        return MatchActionResult.Success;
                    }
                    // 選ぶ部品が候補を記録していれば、選ぶ段階の途中にする (ユーザーの判断、docs/decisions/0036)
                    // 選んで手札に加えるまでがカードの効果なので、カード効果適用終了時は選んだあとに知らせる
                    if (context.CardChoice != null && !IsOver)
                    {
                        _cardChoice = context.CardChoice;
                        _cardChoiceCard = card;
                        _cardChoiceCount = context.CardChoiceCount;
                        return MatchActionResult.Success;
                    }
                    _timings.RaiseCardEffectEnd(player, card);
                    RaiseMatchEndIfOver();
                    return MatchActionResult.Success;
                case PlayResult.NotInHand: return MatchActionResult.NotInHand;
                case PlayResult.NotEnoughCost: return MatchActionResult.NotEnoughCost;
                case PlayResult.CannotApply: return MatchActionResult.CannotApply;
                default:
                    // PlayResult に値が増えたとき、黙って別の理由にすり替えないよう、対応を足すまで例外にする。
                    throw new InvalidOperationException("対応していないカードの使用の結果: " + playResult);
            }
        }

        /// <summary>
        /// 手番を終えて相手の手番にし、相手のコストを補充する。
        /// 最後のターンの後攻の手番を終えたら打ち切りになり、次の手番は始めない (勝敗は <see cref="Result"/> で読む)。
        /// 始めにターン終了時を知らせ、次の手番を始めるときにターン開始時を知らせる 試合が終わったら試合終了時を知らせる (docs/decisions/0025)
        /// </summary>
        /// <param name="actor">操作した人。</param>
        /// <returns>結果。成功以外では手番は変わらない。</returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき。</exception>
        public MatchActionResult EndTurn(PlayerSide actor)
        {
            var refusal = CheckAction(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            var ending = GetPlayer(ActivePlayer);
            // ターン終了時の処理がコストを変えても持ち越しに入るよう、持ち越しより先に知らせる
            _timings.RaiseTurnEnd(ending, _order.TurnNumber);
            // 手番を終える人の残りコストを、その駒の特殊能力の分だけ次の自分の手番に持ち越す (ナイト、#90)。
            ending.Cost.EndTurn(ending.Piece.Kind.CostCarryLimit());
            _order.EndTurn();
            // ターン終了時の処理で勝敗が決まったときも、次の手番は始めない
            if (!_order.IsFinished && !IsOver)
            {
                BeginTurn(GetPlayer(ActivePlayer));
            }
            RaiseMatchEndIfOver();
            return MatchActionResult.Success;
        }

        /// <summary>
        /// 手番を始める。コストの補充とドロー回数の数え直しは必ず対で行う
        /// (片方だけだと、前の手番のドロー回数が残り 1 枚目のコストにならない。#20 のレビュー)。
        /// </summary>
        /// <param name="player">手番を始めるプレイヤー。</param>
        private void BeginTurn(PlayerState<TCard> player)
        {
            // TurnNumber は各自の何回目の手番かと同じ (両者が 1 回ずつで 1 ターン) なので、
            // 「自分の手番が来るたびに増える」コストの量をそのまま引ける。
            player.Cost.StartTurn(_order.TurnNumber);
            player.Cards.StartTurn();
            // 「次の手番に使えるコスト -2」などを補充したあとの値に効かせるため、補充のあとに知らせる (docs/decisions/0025)
            _timings.RaiseTurnStart(player, _order.TurnNumber);
        }

        /// <summary>
        /// 試合が終わっていて、まだ試合終了時を知らせていなければ知らせる 勝敗は体力から読むので、体力を変えうる操作のあとに呼ぶ
        /// </summary>
        private void RaiseMatchEndIfOver()
        {
            if (_matchEndRaised || !IsOver)
            {
                return;
            }
            _matchEndRaised = true;
            _timings.RaiseMatchEnd(GetPlayer(FirstPlayer), GetPlayer(SecondPlayer), Result);
        }

        /// <summary>
        /// 移動・ドロー・カードの使用・手番の終了をしてよいかを確かめる 続きの移動を選ぶ途中と、使ったカードの選ぶ段階の途中は、これらの操作を断る (ユーザーの判断、docs/decisions/0028、0036)
        /// </summary>
        /// <param name="actor">操作した人</param>
        /// <returns>してよければ <see cref="MatchActionResult.Success"/>、だめなら断る理由</returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前のとき</exception>
        private MatchActionResult CheckAction(PlayerSide actor)
        {
            var refusal = CheckActor(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            if (HasFollowUpMove)
            {
                return MatchActionResult.FollowUpMovePending;
            }
            // 選ぶ段階の途中も、選ぶまでほかの操作はできない (ユーザーの判断、docs/decisions/0036)
            return HasCardChoice ? MatchActionResult.CardChoicePending : MatchActionResult.Success;
        }

        /// <summary>操作してよいかを確かめる。試合の終わりを手番より先に見る (終わったあとは誰の操作も断るため)。</summary>
        /// <param name="actor">操作した人。</param>
        /// <returns>してよければ <see cref="MatchActionResult.Success"/>、だめなら断る理由。</returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前のとき。</exception>
        private MatchActionResult CheckActor(PlayerSide actor)
        {
            if (!IsStarted)
            {
                throw new InvalidOperationException("Start を呼んでから操作する。");
            }
            if (IsOver)
            {
                return MatchActionResult.MatchOver;
            }
            return actor == ActivePlayer ? MatchActionResult.Success : MatchActionResult.NotYourTurn;
        }

        /// <summary>プレイヤーの状態を作る。コストはプレイヤーごとに分け、量の決め方は共通にする。</summary>
        /// <param name="side">どちらのプレイヤーか。</param>
        /// <param name="piece">駒。</param>
        /// <param name="deck">山札。</param>
        /// <param name="costSupply">1 ターンのコストの量の決め方。</param>
        /// <returns>プレイヤーの状態。</returns>
        private PlayerState<TCard> CreatePlayer(PlayerSide side, Piece piece, DeckPile<TCard> deck, ICostSupply costSupply)
        {
            var cost = new TurnCost(costSupply);
            return new PlayerState<TCard>(side, piece, cost, deck, new PlayerCards<TCard>(deck, cost, _config));
        }

        /// <summary>駒が指定の持ち主のもので、盤上にあることを確かめる。</summary>
        /// <param name="board">盤。</param>
        /// <param name="piece">駒。</param>
        /// <param name="owner">期待する持ち主。</param>
        /// <param name="name">例外に載せる引数名。</param>
        /// <exception cref="ArgumentNullException"><paramref name="piece"/> が null のとき。</exception>
        /// <exception cref="ArgumentException">持ち主が違う、または盤上にないとき。</exception>
        private static void RequirePiece(GameBoard board, Piece piece, PlayerSide owner, string name)
        {
            if (piece == null) throw new ArgumentNullException(name);
            if (piece.Owner != owner)
            {
                throw new ArgumentException(name + " の持ち主は " + owner + " でなければならない。", name);
            }
            if (!board.TryGetPosition(piece, out _))
            {
                throw new ArgumentException(name + " が盤上にない (初期配置を済ませてから試合を作る)。", name);
            }
        }
    }
}
