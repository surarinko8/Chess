using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;
using Chess.Core.Placements;
using Chess.Core.Timings;

namespace Chess.Core.Cards
{
    /// <summary>
    /// カードを使う場面。効果を与えるときに必要なもの (使った駒と盤) をまとめて渡す (docs/decisions/0018)。
    /// 試合の中では、使ったカード・使ったプレイヤーと相手の状態 (<see cref="CardPlayer"/>)・選んだ行き先も持つ
    /// (効果の部品が手札・山札・コストに触れるため、docs/decisions/0024) 試合の状態を持つのは試合 (Match) で、ここは使う間だけ指す
    /// 駒と盤だけの場面は、攻撃と回復の範囲や問い合わせを試合なしで確かめるために残している
    /// 試合が作る場面は試合のタイミングにもつなぎ、部品のダメージと回復はタイミングを通る (docs/decisions/0025)
    /// 前の部品の結果を後の部品が使えるよう、カードを使うあいだの記録 (<see cref="HasHitEnemy"/>、<see cref="MoveOrigin"/>、<see cref="FollowUpMove"/>、<see cref="CardChoice"/>) も持つ (docs/decisions/0026)
    /// 移動の部品が駒を動かすときも、ダメージと回復と同じく場面を通してタイミングを通る (docs/decisions/0025、#109)
    /// </summary>
    public sealed class CardContext
    {
        /// <summary>カードを使った駒 (使ったプレイヤーの駒)。回復カードはこの駒を回復する。</summary>
        public Piece User { get; }

        /// <summary>盤。駒の位置はここから引く (docs/decisions/0007)。</summary>
        public GameBoard Board { get; }

        /// <summary>使うカード 「1回の手番に1枚だけ」の確かめに使う 駒と盤だけの場面では null</summary>
        public Card Card { get; }

        /// <summary>カードを使ったプレイヤーの状態 駒と盤だけの場面では null</summary>
        public CardPlayer Player { get; }

        /// <summary>相手のプレイヤーの状態 駒と盤だけの場面では null</summary>
        public CardPlayer Opponent { get; }

        /// <summary>
        /// 選んだ行き先のマス 移動補助カード (#109) が、カードの出す候補のマスから選ばれた行き先を受け取る (docs/decisions/0024)
        /// 行き先を選ばないカードでは null
        /// </summary>
        public BoardPosition? Destination { get; }

        /// <summary>
        /// 試合のタイミング (docs/decisions/0025) ダメージと回復をタイミングを通して与えるために、試合の中の場面だけが持つ
        /// 駒と盤だけの場面と、試合の外で作った場面では null
        /// </summary>
        internal EffectTimings Timings { get; }

        /// <summary>
        /// 効果の部品が使う乱数 (鴉の密書が捨てるカードを選ぶ、#110) 試合が注入したものを試合の中の場面だけが持つ
        /// 駒と盤だけの場面と、試合の外で作った場面では null
        /// </summary>
        internal Random Random { get; }

        /// <summary>
        /// カードを使うあいだの記録「このカードの攻撃が敵の駒に当たったか」(docs/decisions/0026)
        /// 攻撃の部品 (<see cref="AttackEffect"/>) が書き、後ろに並べた部品 (祈りの灯火の回復など) が条件 (<see cref="HitEnemyCondition"/>) で読む
        /// 当たったとは、範囲に敵の駒がいてダメージの対象になったこと (ダメージがタイミングで 0 に減っても当たり、ユーザーの判断)
        /// 書けるのは Core の中だけで、使うたびに <see cref="CardActions"/> が効果を与える前に消す
        /// </summary>
        public bool HasHitEnemy { get; private set; }

        /// <summary>
        /// カードを使うあいだの記録「カードで移動する前にいたマス」(陽動の蹄、#109、docs/decisions/0026 の 1-A)
        /// 移動の部品 (<see cref="MoveEffect"/>) が動かす前に書き、後ろに並べた部品 (<see cref="MoveOriginRange"/> の攻撃) が読む まだ動いていなければ null
        /// 書けるのは Core の中だけで、使うたびに <see cref="CardActions"/> が効果を与える前に消す
        /// </summary>
        public BoardPosition? MoveOrigin { get; private set; }

        /// <summary>
        /// カードを使うあいだの記録「続けてもう一度動いてよい移動」(千鳥足の行軍、#109、docs/decisions/0028)
        /// 部品 (<see cref="FollowUpMoveEffect"/>) が書き、試合 (Match) がカードを使い終えたあとに読んで、2 回目を選ぶ途中の状態にする なければ null
        /// 書けるのは Core の中だけで、使うたびに <see cref="CardActions"/> が効果を与える前に消す
        /// </summary>
        public MoveEffect FollowUpMove { get; private set; }

        /// <summary>
        /// カードを使うあいだの記録「使ったあとに選ぶカード」(古い地図・拾い物、#136、docs/decisions/0036)
        /// 部品 (<see cref="CardChoiceEffect"/>) が書き、試合 (Match) がカードを使い終えたあとに読んで、選ぶ途中の状態にする なければ null
        /// 書けるのは Core の中だけで、使うたびに <see cref="CardActions"/> が効果を与える前に消す
        /// </summary>
        public CardChoiceEffect CardChoice { get; private set; }

        /// <summary>選ぶ候補の枚数 <see cref="CardChoice"/> がなければ 0</summary>
        public int CardChoiceCount { get; private set; }

        /// <summary>候補のマスを確かめるときの作業用のバッファ 使えるかの確かめで一覧を毎回作らないよう、場面ごとに 1 つを初めて使うときに作る</summary>
        private List<BoardPosition> _scratchPositions;

        /// <summary>使った駒と盤を指定して作る。</summary>
        /// <param name="user">カードを使った駒。</param>
        /// <param name="board">盤。</param>
        /// <exception cref="ArgumentNullException">引数が null のとき。</exception>
        public CardContext(Piece user, GameBoard board)
        {
            User = user ?? throw new ArgumentNullException(nameof(user));
            Board = board ?? throw new ArgumentNullException(nameof(board));
        }

        /// <summary>試合の中の場面を作る 使った駒は使ったプレイヤーの駒になる</summary>
        /// <param name="card">使うカード</param>
        /// <param name="player">カードを使ったプレイヤー</param>
        /// <param name="opponent">相手のプレイヤー</param>
        /// <param name="board">盤</param>
        /// <param name="destination">選んだ行き先のマス 選ばないカードでは null</param>
        /// <exception cref="ArgumentNullException"><paramref name="destination"/> 以外の引数が null のとき</exception>
        /// <exception cref="ArgumentException">使ったプレイヤーと相手が同じ側のとき</exception>
        public CardContext(Card card, CardPlayer player, CardPlayer opponent, GameBoard board, BoardPosition? destination = null)
            : this(card, player, opponent, board, destination, null, null)
        {
        }

        /// <summary>試合のタイミングにつないだ場面を作る 作るのは試合 (Match.TryUseCard) だけ</summary>
        /// <param name="card">使うカード</param>
        /// <param name="player">カードを使ったプレイヤー</param>
        /// <param name="opponent">相手のプレイヤー</param>
        /// <param name="board">盤</param>
        /// <param name="destination">選んだ行き先のマス 選ばないカードでは null</param>
        /// <param name="timings">試合のタイミング null ならダメージと回復を駒の体力にじかに与える</param>
        /// <param name="random">効果の部品が使う乱数 試合の外の場面では null</param>
        /// <exception cref="ArgumentNullException"><paramref name="destination"/>・<paramref name="timings"/>・<paramref name="random"/> 以外の引数が null のとき</exception>
        /// <exception cref="ArgumentException">使ったプレイヤーと相手が同じ側のとき</exception>
        internal CardContext(Card card, CardPlayer player, CardPlayer opponent, GameBoard board, BoardPosition? destination, EffectTimings timings,
            Random random)
        {
            Card = card ?? throw new ArgumentNullException(nameof(card));
            Player = player ?? throw new ArgumentNullException(nameof(player));
            Opponent = opponent ?? throw new ArgumentNullException(nameof(opponent));
            Board = board ?? throw new ArgumentNullException(nameof(board));
            if (player.Side == opponent.Side)
            {
                throw new ArgumentException("相手は使ったプレイヤーと違う側でなければならない", nameof(opponent));
            }
            User = player.Piece;
            Destination = destination;
            Timings = timings;
            Random = random;
        }

        /// <summary>敵の駒に当たったことを記録する 攻撃の部品が呼ぶ</summary>
        internal void RecordHitEnemy()
        {
            HasHitEnemy = true;
        }

        /// <summary>カードで移動する前にいたマスを記録する 移動の部品が呼ぶ</summary>
        /// <param name="origin">動く前のマス</param>
        internal void RecordMoveOrigin(BoardPosition origin)
        {
            MoveOrigin = origin;
        }

        /// <summary>続けてもう一度動いてよい移動を記録する 続きの移動の部品が呼ぶ</summary>
        /// <param name="move">2 回目の移動の部品</param>
        internal void RecordFollowUpMove(MoveEffect move)
        {
            FollowUpMove = move;
        }

        /// <summary>使ったあとに選ぶカードを記録する 選ぶ部品が呼ぶ</summary>
        /// <param name="choice">選ぶ部品</param>
        /// <param name="count">候補の枚数 1 以上</param>
        internal void RecordCardChoice(CardChoiceEffect choice, int count)
        {
            CardChoice = choice;
            CardChoiceCount = count;
        }

        /// <summary>
        /// 使うあいだの記録を消す 同じ場面で使い直したときに、前に使ったときの記録を後の部品が読まないよう、効果を与える前に呼ぶ
        /// </summary>
        internal void ClearRecord()
        {
            HasHitEnemy = false;
            MoveOrigin = null;
            FollowUpMove = null;
            CardChoice = null;
            CardChoiceCount = 0;
        }

        /// <summary>
        /// 盤に置かれたもの (罠) の置き場 (#134、docs/decisions/0033) 罠を置く部品と角灯が使う
        /// 置き場は試合のタイミングが持つので、試合の外の場面では使えない
        /// </summary>
        /// <returns>置き場</returns>
        /// <exception cref="InvalidOperationException">試合のタイミングにつないでいない場面 (試合の外) のとき</exception>
        internal PlacedObjects RequirePlacements()
        {
            return Timings?.Placements ?? throw new InvalidOperationException("盤に置くものは試合の中の場面でだけ扱える");
        }

        /// <summary>候補のマスを確かめるときの作業用のバッファ 部品が使い終えたら空にして返す</summary>
        internal List<BoardPosition> ScratchPositions => _scratchPositions ?? (_scratchPositions = new List<BoardPosition>());

        /// <summary>
        /// 駒をカードの効果で行き先へ動かしてよいかを返す 状態は変えない
        /// 試合の中では、移動開始時の処理が断らないかを見る (移動の種類はカード、コストは払わないので 0、docs/decisions/0025) 試合の外の場面ではいつも true
        /// 盤の上で行けるか (形・空いているか) は呼び出し側が確かめる
        /// </summary>
        /// <param name="piece">動かす駒 盤上にあること</param>
        /// <param name="destination">行き先</param>
        /// <returns>動かしてよければ true</returns>
        internal bool CanMoveByCard(Piece piece, BoardPosition destination)
        {
            if (Timings == null)
            {
                return true;
            }
            Board.TryGetPosition(piece, out var from);
            return Timings.TryGetMoveCost(Player, piece, from, destination, MoveKind.Card, 0, out _);
        }

        /// <summary>
        /// 駒をカードの効果で行き先へ動かす 移動の部品はこれを通して動かす 行けることは呼び出し側が確かめておく
        /// 試合の中では移動中と移動終了時を通る (移動の種類はカード、払ったコストは 0、docs/decisions/0025) 試合の外の場面では盤でじかに動かす
        /// </summary>
        /// <param name="piece">動かす駒</param>
        /// <param name="destination">行き先</param>
        /// <param name="jump">間のマスを飛び越える移動なら true (移動中を止まるマスだけで呼ぶ)</param>
        /// <exception cref="InvalidOperationException">行き先 (飛び越えない移動では途中のマスも) に入れなかったとき</exception>
        internal void MoveByCard(Piece piece, BoardPosition destination, bool jump)
        {
            if (Timings == null)
            {
                if (!Board.TryMoveTo(piece, destination))
                {
                    throw new InvalidOperationException("行き先のマスに入れない (行けることを確かめてから動かす): " + destination);
                }
                return;
            }
            Timings.MovePiece(Player, piece, destination, MoveKind.Card, jump, 0);
        }

        /// <summary>
        /// 駒にダメージを与える 効果の部品はこれを通して与える
        /// 試合の中ではダメージを与えるとき・受けるときを通して量が変わる (docs/decisions/0025) 試合の外の場面では体力にじかに与える
        /// </summary>
        /// <param name="target">ダメージを受ける駒</param>
        /// <param name="amount">元のダメージの量 0 以上 試合の中では 0 でもタイミングを通る (「次の攻撃 +2」で 2 になりうる、#120)</param>
        internal void DealDamage(Piece target, int amount)
        {
            if (Timings == null)
            {
                // 試合の外の場面には量を変える処理がないので、0 ならそのまま何も起きない 体力のダメージは 1 以上しか受け付けない
                if (amount > 0)
                {
                    target.Health.Damage(amount);
                }
                return;
            }
            Timings.DealDamage(Player, target, amount, Card);
        }

        /// <summary>
        /// 駒を回復する 効果の部品はこれを通して回復する
        /// 試合の中では、体力が実際に増えたときに回復したときを知らせる (docs/decisions/0025) 試合の外の場面では体力にじかに与える
        /// </summary>
        /// <param name="target">回復する駒</param>
        /// <param name="amount">回復量 1 以上</param>
        internal void Heal(Piece target, int amount)
        {
            if (Timings == null)
            {
                target.Health.Heal(amount);
                return;
            }
            Timings.Heal(target, amount, Card);
        }
    }
}
