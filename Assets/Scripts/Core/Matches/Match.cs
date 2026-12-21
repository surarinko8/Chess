using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Pieces;
using Chess.Core.Results;
using Chess.Core.Turns;

namespace Chess.Core.Matches
{
    /// <summary>
    /// 1 試合の状態と、手番の操作の入口 (docs/design/game-design.md「ターンとコスト」「デッキと手札」「勝敗」、#23)。
    /// docs/decisions/0019 により、盤・両プレイヤーの状態・手番の順番をここにまとめ、移動・ドロー・手番の終了はすべてこのクラスのメソッドを通す。
    /// 手番でない人の操作と、試合が終わったあとの操作は断る。画面・CPU・オンラインは、操作した人 (<see cref="PlayerSide"/>) を付けて呼ぶ。
    /// <para>
    /// 盤は初期配置が済んだものを受け取る (初期配置の順番は Q-08 で未決定)。1 ターンのコストの量は未決定 (Q-03) なので <see cref="ICostSupply"/> で外から渡す。
    /// カードの使用は、#21 のカードの仕組みができてから足す。
    /// </para>
    /// </summary>
    /// <typeparam name="TCard">カードの型 (#21 のカードと独立させるためジェネリック)。</typeparam>
    public sealed class Match<TCard>
    {
        /// <summary>設定 (最初の手札の枚数など)。</summary>
        private readonly GameConfig _config;

        /// <summary>手番の順番とターンの数え方。</summary>
        private readonly TurnOrder _order;

        /// <summary>1P の状態。</summary>
        private readonly PlayerState<TCard> _player1;

        /// <summary>2P の状態。</summary>
        private readonly PlayerState<TCard> _player2;

        /// <summary>盤。駒の位置はここだけが持つ (docs/decisions/0007)。</summary>
        public GameBoard Board { get; }

        /// <summary><see cref="Start"/> を呼んだか。</summary>
        public bool IsStarted { get; private set; }

        /// <summary>先攻 (白) のプレイヤー。作るときに乱数で決まる。</summary>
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
        /// 試合を作る。先攻後攻はここで乱数で決まる。手札を配って手番を始めるのは <see cref="Start"/>。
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
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            Board = board ?? throw new ArgumentNullException(nameof(board));
            if (player1Deck == null) throw new ArgumentNullException(nameof(player1Deck));
            if (player2Deck == null) throw new ArgumentNullException(nameof(player2Deck));
            if (costSupply == null) throw new ArgumentNullException(nameof(costSupply));
            if (random == null) throw new ArgumentNullException(nameof(random));
            RequirePiece(board, player1Piece, PlayerSide.Player1, nameof(player1Piece));
            RequirePiece(board, player2Piece, PlayerSide.Player2, nameof(player2Piece));

            _player1 = CreatePlayer(PlayerSide.Player1, player1Piece, player1Deck, costSupply);
            _player2 = CreatePlayer(PlayerSide.Player2, player2Piece, player2Deck, costSupply);
            _order = TurnOrder.CreateRandom(random, config.DrawTurnLimit);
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

        /// <summary>手番の人の駒を 1 マス動かし、移動のコスト (<see cref="TurnActions.MoveCost"/>) を払う。</summary>
        /// <param name="actor">操作した人。</param>
        /// <param name="direction">進む向き。</param>
        /// <returns>結果。成功以外では盤もコストも変わらない。</returns>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> の前に呼んだとき。</exception>
        public MatchActionResult TryMove(PlayerSide actor, Direction direction)
        {
            var refusal = CheckActor(actor);
            if (refusal != MatchActionResult.Success)
            {
                return refusal;
            }
            var player = GetPlayer(actor);
            // TurnActions.TryMove は失敗の理由を返さないので、画面で理由を出せるよう先に見分ける。
            if (!player.Cost.CanPay(TurnActions.MoveCost))
            {
                return MatchActionResult.NotEnoughCost;
            }
            return TurnActions.TryMove(Board, player.Cost, player.Piece, direction)
                ? MatchActionResult.Success
                : MatchActionResult.CannotMove;
        }

        /// <summary>
        /// 手番の人の駒が今動けるマスを、呼び出し側のバッファに書く (docs/decisions/0016)。
        /// 試合の前後と、コストが足りないときは空にする。
        /// </summary>
        /// <param name="results">結果の書き込み先。最初に空にしてから書く。</param>
        /// <exception cref="ArgumentNullException"><paramref name="results"/> が null のとき。</exception>
        public void GetMovablePositions(List<BoardPosition> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            if (!IsStarted || IsOver)
            {
                results.Clear();
                return;
            }
            var player = GetPlayer(ActivePlayer);
            TurnActions.GetMovablePositions(Board, player.Cost, player.Piece, results);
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
