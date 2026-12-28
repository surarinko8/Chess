using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Moves;
using Chess.Core.Pieces;
using Chess.Core.Results;
using Chess.Core.Turns;

namespace Chess.Core.Matches
{
    /// <summary>
    /// 1 試合の状態と、手番の操作の入口 (docs/design/game-design.md「ターンとコスト」「デッキと手札」「勝敗」、#23)。
    /// docs/decisions/0019 により、盤・両プレイヤーの状態・手番の順番をここにまとめ、移動・ドロー・カードの使用・手番の終了はすべてこのクラスのメソッドを通す。
    /// 手番でない人の操作と、試合が終わったあとの操作は断る。画面・CPU・オンラインは、操作した人 (<see cref="PlayerSide"/>) を付けて呼ぶ。
    /// <para>
    /// 盤は初期配置が済んだものを受け取る (初期配置の順番は Q-08 で未決定)。1 ターンのコストの量は未決定 (Q-03) なので <see cref="ICostSupply"/> で外から渡す。
    /// カードの使用は #21 の <see cref="CardActions.TryUse"/> に任せる (docs/decisions/0018)。
    /// 移動の行き先とコストは、駒の種類ごとの移動の規則 (<see cref="MoveRules"/>) で決まる (#89、docs/decisions/0021)。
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
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき。</exception>
        /// <exception cref="ArgumentException">駒の持ち主が違う、または駒が盤上にないとき。</exception>
        public Match(GameConfig config, GameBoard board, Piece player1Piece, Piece player2Piece,
            DeckPile<TCard> player1Deck, DeckPile<TCard> player2Deck, ICostSupply costSupply, Random random)
            : this(config, board, player1Piece, player2Piece, player1Deck, player2Deck, costSupply, CreateRandomOrder(config, random))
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
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき。</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="firstPlayer"/> が定義されていない値のとき。</exception>
        /// <exception cref="ArgumentException">駒の持ち主が違う、または駒が盤上にないとき。</exception>
        public Match(GameConfig config, GameBoard board, Piece player1Piece, Piece player2Piece,
            DeckPile<TCard> player1Deck, DeckPile<TCard> player2Deck, ICostSupply costSupply, PlayerSide firstPlayer)
            : this(config, board, player1Piece, player2Piece, player1Deck, player2Deck, costSupply, CreateFixedOrder(config, firstPlayer))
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
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき。</exception>
        /// <exception cref="ArgumentException">駒の持ち主が違う、または駒が盤上にないとき。</exception>
        private Match(GameConfig config, GameBoard board, Piece player1Piece, Piece player2Piece,
            DeckPile<TCard> player1Deck, DeckPile<TCard> player2Deck, ICostSupply costSupply, TurnOrder order)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            Board = board ?? throw new ArgumentNullException(nameof(board));
            if (player1Deck == null) throw new ArgumentNullException(nameof(player1Deck));
            if (player2Deck == null) throw new ArgumentNullException(nameof(player2Deck));
            if (costSupply == null) throw new ArgumentNullException(nameof(costSupply));
            RequirePiece(board, player1Piece, PlayerSide.Player1, nameof(player1Piece));
            RequirePiece(board, player2Piece, PlayerSide.Player2, nameof(player2Piece));

            _player1 = CreatePlayer(PlayerSide.Player1, player1Piece, player1Deck, costSupply);
            _player2 = CreatePlayer(PlayerSide.Player2, player2Piece, player2Deck, costSupply);
            _order = order;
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
        /// 試合を始める。両者の山札をシャッフルし、先攻に最初の手札 (GameConfig.InitialHandSize 枚)、
        /// 後攻にそれより 1 枚多く配ってから (Q-06、後攻のハンデ)、先攻の 1 ターン目の手番を始める。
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
            BeginTurn(first);
        }

        /// <summary>
        /// 手番の人の駒を行き先へ動かし、その移動のコスト (駒の種類ごとの規則で決まる) を払う (#89)。
        /// 1 回の手番の中で、コストがある限り何回でも呼べる。
        /// </summary>
        /// <param name="actor">操作した人。</param>
        /// <param name="destination">行き先のマス。</param>
        /// <returns>
        /// 結果。成功以外では盤もコストも変わらない。行き先がその駒の動ける範囲にない (盤の外・駒のいるマス・途中を駒に遮られたマスを含む) ときは
        /// <see cref="MatchActionResult.CannotMove"/>、行けるがコストが足りないときは <see cref="MatchActionResult.NotEnoughCost"/>。
        /// </returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき。</exception>
        public MatchActionResult TryMoveTo(PlayerSide actor, BoardPosition destination)
        {
            var refusal = CheckActor(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            var player = GetPlayer(actor);
            // TurnActions.TryMoveTo は失敗の理由を返さないので、画面で理由を出せるよう先に見分ける。
            // 行き先ごとにコストが違うので、行けるかを先に調べてから、そのコストを払えるかを見る。
            if (!MoveRules.For(player.Piece.Kind).TryGetMoveCost(Board, player.Piece, destination, out var moveCost))
            {
                return MatchActionResult.CannotMove;
            }
            if (!player.Cost.CanPay(moveCost))
            {
                return MatchActionResult.NotEnoughCost;
            }
            return TurnActions.TryMoveTo(Board, player.Cost, player.Piece, destination)
                ? MatchActionResult.Success
                : MatchActionResult.CannotMove;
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
            var refusal = CheckActor(actor);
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
        /// </summary>
        /// <param name="results">結果の書き込み先。最初に空にしてから書く。</param>
        /// <exception cref="ArgumentNullException"><paramref name="results"/> が null のとき。</exception>
        public void GetMoveOptions(List<MoveOption> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            if (!IsStarted || IsOver)
            {
                results.Clear();
                return;
            }
            var player = GetPlayer(ActivePlayer);
            MoveRules.For(player.Piece.Kind).GetMoveOptions(Board, player.Piece, results);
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
            TurnActions.GetAffordableMoveOptions(Board, player.Cost, player.Piece, _moveOptionsBuffer);
            for (int i = 0; i < _moveOptionsBuffer.Count; i++)
            {
                results.Add(_moveOptionsBuffer[i].Destination);
            }
            // 作業用なので、次に呼ぶまで古い一覧を残さない
            _moveOptionsBuffer.Clear();
        }

        /// <summary>手番の人がコストを払って 1 枚引く (1 枚目と 2 枚目以降でコストが違う)。</summary>
        /// <param name="actor">操作した人。</param>
        /// <returns>結果。成功以外では山札・手札・コストは変わらない。</returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき。ドローの結果 (DrawResult) が対応していない値のとき。</exception>
        public MatchActionResult TryDraw(PlayerSide actor)
        {
            var refusal = CheckActor(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            var drawResult = GetPlayer(actor).Cards.TryDraw();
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
        /// </summary>
        /// <param name="actor">操作した人。</param>
        /// <param name="card">使うカード。操作した人の手札にあること。</param>
        /// <returns>結果。成功以外では手札・捨て札・コストは変わらず、効果も与えない。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="card"/> が null のとき。</exception>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき。カードの使用の結果 (PlayResult) が対応していない値のとき。</exception>
        public MatchActionResult TryUseCard(PlayerSide actor, TCard card)
        {
            // null は呼び出し側の誤りなので、手番かどうかに関係なく止める。
            if (card == null) throw new ArgumentNullException(nameof(card));
            var refusal = CheckActor(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            var player = GetPlayer(actor);
            // 効果の部品が使った人と相手の手札・山札・コストに触れられるよう、両者の状態を場面に入れる (docs/decisions/0024)
            var context = new CardContext(card, player, GetPlayer(OpponentOf(actor)), Board);
            var playResult = CardActions.TryUse(player.Cards, card, context);
            switch (playResult)
            {
                case PlayResult.Success: return MatchActionResult.Success;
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
        /// </summary>
        /// <param name="actor">操作した人。</param>
        /// <returns>結果。成功以外では手番は変わらない。</returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき。</exception>
        public MatchActionResult EndTurn(PlayerSide actor)
        {
            var refusal = CheckActor(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            // 手番を終える人の残りコストを、その駒の特殊能力の分だけ次の自分の手番に持ち越す (ナイト、#90)。
            var ending = GetPlayer(ActivePlayer);
            ending.Cost.EndTurn(ending.Piece.Kind.CostCarryLimit());
            _order.EndTurn();
            if (!_order.IsFinished)
            {
                BeginTurn(GetPlayer(ActivePlayer));
            }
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
        }

        /// <summary>相手のプレイヤーを返す</summary>
        /// <param name="side">どちらのプレイヤーか</param>
        /// <returns>もう一方のプレイヤー</returns>
        private static PlayerSide OpponentOf(PlayerSide side)
        {
            return side == PlayerSide.Player1 ? PlayerSide.Player2 : PlayerSide.Player1;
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
