using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Pieces;
using Chess.Core.Placements;
using Chess.Core.Results;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 1 試合のタイミング (<see cref="EffectTiming"/>) を、決まった一覧の処理 (<see cref="TimingRule"/>) に順に知らせる (docs/decisions/0025)
    /// 試合 (Match) は進行の決まった場所でここを呼ぶだけにし、効果を働かせる処理を足すときに試合の進行の書き方を変えなくてよいようにする
    /// ダメージ・回復・駒の移動は、タイミングを通すためにここで行う (カードの部品は場面を通してここを呼ぶ)
    /// 盤に置かれたもの (罠) の置き場もここが持ち、罠を置く部品は場面を通して、発動させる処理 (TrapRule) は直接読む (#134、docs/decisions/0033)
    /// </summary>
    internal sealed class EffectTimings
    {
        /// <summary>処理の一覧 既定の処理のあとに、試合を作るときに渡された処理を並べる 試合のあいだ変わらない</summary>
        private readonly TimingRule[] _rules;

        /// <summary>盤</summary>
        private readonly GameBoard _board;

        /// <summary>1P</summary>
        private readonly CardPlayer _player1;

        /// <summary>2P</summary>
        private readonly CardPlayer _player2;

        /// <summary>移動開始時に渡すもの 動けるマスの問い合わせで行き先ごとに作らないよう使い回す (docs/decisions/0016 と同じ考え)</summary>
        private readonly MoveStartArgs _moveStartArgs = new MoveStartArgs();

        /// <summary>ドロー時に渡すもの 使い回す</summary>
        private readonly DrawArgs _drawArgs = new DrawArgs();

        /// <summary>カード使用時に渡すもの 使い回す</summary>
        private readonly CardUseArgs _cardUseArgs = new CardUseArgs();

        /// <summary>盤に置かれたもの (罠) の置き場 相手に見えない罠を外から読めないよう、Core の中だけに持つ (ユーザーの判断、#134、docs/decisions/0033)</summary>
        internal PlacedObjects Placements { get; } = new PlacedObjects();

        /// <summary>作る</summary>
        /// <param name="board">盤</param>
        /// <param name="player1">1P</param>
        /// <param name="player2">2P</param>
        /// <param name="extraRules">既定の処理のあとに並べる処理 (テストなど) なければ null</param>
        /// <exception cref="ArgumentException"><paramref name="extraRules"/> が null を含むとき</exception>
        internal EffectTimings(GameBoard board, CardPlayer player1, CardPlayer player2, IEnumerable<TimingRule> extraRules)
        {
            _board = board;
            _player1 = player1;
            _player2 = player2;
            // 既定の処理を先に並べる 足した処理からは、既定の処理が欄を変えたあとの値が見える
            // 続く効果 (#110、docs/decisions/0030) のうち、量を置き換える鉛の足枷は、量を足し引きする処理より前に並べる (docs/decisions/0025 の 2-A)
            // 罠でかかる毒の薔薇の +1 はコストを足すので、置き換える鉛の足枷の後ろに並べる (#134)
            // 手番の始めに働く、罠の次の手番から効く分 (#134) と薬草の干し場の回復 (#137) は、互いの欄を読まないので順に意味はない
            // 次の手番のコストの「-」(#136) は、「+」を足したあとに引いて 0 で止めるため、NextTurnCostBonusRule の後ろに並べる
            // 手番の始めに働くもののうち、順に意味があるのはこの「+」と「-」だけ 狼煙のドロー (#136) は効果で引くドローでコストを変える処理が効かず、
            // 罠の次の手番から効く分 (移動補助カード・移動のコスト) と薬草の干し場の回復とも互いの欄を読まないので、ほかとの順に意味はない
            var rules = new List<TimingRule>
            {
                new HealCountRule(), new MoveCountRule(), new ForwardDiagonalStepCountRule(), new TurnSpendingCountRule(),
                new LeadShackleRule(), new MoveCostIncreaseRule(), new DrawCostIncreaseRule(), new MoveSupportCostDiscountRule(),
                new AttackDamageBonusRule(), new AttackDamageReductionRule(), new DamageReductionRule(), new NextTurnCostBonusRule(),
                new PendingLastingEffectRule(), new MoveLockRule(), new MoveSupportBanRule(), new TrapRule(this),
                new HealAtTurnStartRule(this),
                new NextTurnCostPenaltyRule(), new NextTurnDrawRule(), new MatchAttackDamageBonusRule(),
            };
            if (extraRules != null)
            {
                foreach (var rule in extraRules)
                {
                    if (rule == null)
                    {
                        throw new ArgumentException("タイミングの処理の一覧に null が入っている", nameof(extraRules));
                    }
                    rules.Add(rule);
                }
            }
            _rules = rules.ToArray();
        }

        /// <summary>試合開始時を知らせる</summary>
        /// <param name="first">先攻のプレイヤー</param>
        /// <param name="second">後攻のプレイヤー</param>
        internal void RaiseMatchStart(CardPlayer first, CardPlayer second)
        {
            var args = new MatchTimingArgs(_board, first, second);
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnMatchStart(args);
            }
        }

        /// <summary>ターン開始時を知らせる</summary>
        /// <param name="player">手番を始めるプレイヤー</param>
        /// <param name="turnNumber">ターン番号</param>
        internal void RaiseTurnStart(CardPlayer player, int turnNumber)
        {
            var args = new TurnTimingArgs(_board, player, OpponentOf(player), turnNumber);
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnTurnStart(args);
            }
        }

        /// <summary>ターン終了時を知らせる</summary>
        /// <param name="player">手番を終えるプレイヤー</param>
        /// <param name="turnNumber">ターン番号</param>
        internal void RaiseTurnEnd(CardPlayer player, int turnNumber)
        {
            var args = new TurnTimingArgs(_board, player, OpponentOf(player), turnNumber);
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnTurnEnd(args);
            }
        }

        /// <summary>試合終了時を知らせる</summary>
        /// <param name="first">先攻のプレイヤー</param>
        /// <param name="second">後攻のプレイヤー</param>
        /// <param name="result">決まった勝敗</param>
        internal void RaiseMatchEnd(CardPlayer first, CardPlayer second, MatchResult result)
        {
            var args = new MatchEndArgs(_board, first, second, result);
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnMatchEnd(args);
            }
        }

        /// <summary>
        /// 移動開始時を知らせ、払う移動のコストを決める 状態は変えないので、動けるマスの問い合わせからも呼べる
        /// </summary>
        /// <param name="actor">手番のプレイヤー</param>
        /// <param name="piece">動く駒</param>
        /// <param name="from">動く前のマス</param>
        /// <param name="destination">行き先のマス</param>
        /// <param name="kind">移動の種類</param>
        /// <param name="baseCost">駒の規則で決まった元のコスト カードの移動では 0</param>
        /// <param name="cost">払うコスト 0 以上 カードの移動では処理が変えても 0</param>
        /// <returns>処理が移動を断らなければ true</returns>
        internal bool TryGetMoveCost(CardPlayer actor, Piece piece, BoardPosition from, BoardPosition destination,
            MoveKind kind, int baseCost, out int cost)
        {
            var args = _moveStartArgs;
            args.Reset(_board, actor, PlayerOf(piece), piece, kind, from, destination, kind == MoveKind.Normal ? baseCost : 0);
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnMoveStart(args);
            }
            // コストの変更は通常の移動だけに効く (鉛の足枷は移動補助カードの移動に効かない、docs/decisions/0025)
            cost = kind == MoveKind.Normal ? Math.Max(0, args.Cost) : 0;
            return !args.IsCanceled;
        }

        /// <summary>
        /// 駒を行き先へ動かし、移動中と移動終了時を知らせる 行けるか・コストを払えるかは呼び出し側が確かめておく
        /// まっすぐな移動は入ったマスごとに 1 マスずつ進め、そのたびに移動中を知らせる 飛び越える移動は止まるマスだけ 1 回知らせる
        /// </summary>
        /// <param name="actor">手番のプレイヤー</param>
        /// <param name="piece">動かす駒</param>
        /// <param name="destination">行き先のマス</param>
        /// <param name="kind">移動の種類</param>
        /// <param name="jump">
        /// 間のマスを飛び越える移動なら true (渡し舟など、#109) 縦・横・斜めにまっすぐでない移動 (ナイトの L 字、どこへでも) は、これによらず飛び越える移動として扱う
        /// </param>
        /// <param name="paidCost">この移動で払ったコスト</param>
        /// <exception cref="InvalidOperationException">途中か行き先のマスに入れなかったとき (呼び出し側が行けることを確かめていない)</exception>
        internal void MovePiece(CardPlayer actor, Piece piece, BoardPosition destination, MoveKind kind, bool jump, int paidCost)
        {
            _board.TryGetPosition(piece, out var from);
            var mover = PlayerOf(piece);
            int dx = destination.X - from.X;
            int dy = destination.Y - from.Y;
            int distance = Math.Max(Math.Abs(dx), Math.Abs(dy));
            bool straight = (dx == 0 || Math.Abs(dx) == distance) && (dy == 0 || Math.Abs(dy) == distance);
            if (!jump && straight)
            {
                // 移動中は入ったマスごとに呼ぶ (docs/decisions/0025) 処理からは駒がそのマスにいるように見せるため、1 マスずつ進める
                int stepX = Math.Sign(dx);
                int stepY = Math.Sign(dy);
                for (int d = 1; d <= distance; d++)
                {
                    var square = new BoardPosition(from.X + stepX * d, from.Y + stepY * d);
                    Step(piece, square);
                    RaiseMoving(actor, mover, piece, kind, square);
                }
            }
            else
            {
                Step(piece, destination);
                RaiseMoving(actor, mover, piece, kind, destination);
            }
            var endArgs = new MoveEndArgs(_board, actor, mover, piece, kind, from, destination, paidCost);
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnMoveEnd(endArgs);
            }
        }

        /// <summary>
        /// ドロー時を知らせ、払うドローのコストを決める 状態は変えないので、次のドローのコストの問い合わせからも呼べる
        /// </summary>
        /// <param name="player">引くプレイヤー</param>
        /// <param name="kind">ドローの種類</param>
        /// <param name="baseCost">元のドローのコスト 効果で引くときは 0</param>
        /// <returns>払うコスト 0 以上 効果で引くときは処理が変えても 0</returns>
        internal int RaiseDraw(CardPlayer player, DrawKind kind, int baseCost)
        {
            var args = _drawArgs;
            args.Reset(player, OpponentOf(player), kind, kind == DrawKind.Normal ? baseCost : 0);
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnDraw(args);
            }
            // コストの変更は通常のドローだけに効く (霧の帳はコストを払うドローの話、docs/decisions/0025)
            return kind == DrawKind.Normal ? Math.Max(0, args.Cost) : 0;
        }

        /// <summary>カード使用時を知らせ、払うカードのコストを決める 状態は変えない</summary>
        /// <param name="player">カードを使うプレイヤー</param>
        /// <param name="card">使うカード</param>
        /// <param name="cost">払うコスト 0 以上</param>
        /// <returns>処理が使用を断らなければ true</returns>
        internal bool TryGetCardCost(CardPlayer player, Card card, out int cost)
        {
            var args = _cardUseArgs;
            args.Reset(_board, player, OpponentOf(player), card);
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnCardUse(args);
            }
            cost = Math.Max(0, args.Cost);
            return !args.IsCanceled;
        }

        /// <summary>カード効果適用終了時を知らせる</summary>
        /// <param name="player">カードを使ったプレイヤー</param>
        /// <param name="card">使ったカード</param>
        internal void RaiseCardEffectEnd(CardPlayer player, Card card)
        {
            var args = new CardEffectEndArgs(_board, player, OpponentOf(player), card);
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnCardEffectEnd(args);
            }
        }

        /// <summary>
        /// 駒にダメージを与える ダメージを与えるときの処理をすべて呼んでから受けるときの処理を呼び、最後に 0 で切って体力を減らす
        /// 自分へのダメージも両方を通す (ユーザーの判断、docs/decisions/0025)
        /// </summary>
        /// <param name="source">ダメージを与えるプレイヤー</param>
        /// <param name="target">ダメージを受ける駒</param>
        /// <param name="amount">
        /// 元のダメージの量 0 以上 0 でも与えるとき・受けるときを通す (元のダメージが 0 の攻撃にも「次の攻撃 +2」を効かせる、ユーザーの判断、#120)
        /// </param>
        /// <param name="card">もとになったカード なければ null</param>
        internal void DealDamage(CardPlayer source, Piece target, int amount, Card card)
        {
            var args = new DamageArgs(_board, source, PlayerOf(target), target, card, amount);
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnDealDamage(args);
            }
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnTakeDamage(args);
            }
            // 途中ではマイナスでもよく、全部の処理が終わってから 0 で切る 体力のダメージは 1 以上しか受け付けないので、0 なら減らさない
            int final = Math.Max(0, args.Amount);
            if (final > 0)
            {
                target.Health.Damage(final);
            }
        }

        /// <summary>
        /// 駒を回復する 体力が実際に増えたときだけ回復したときを知らせる (満タンで増えなかったときは呼ばない、ユーザーの判断、docs/decisions/0025)
        /// </summary>
        /// <param name="target">回復する駒</param>
        /// <param name="amount">回復量 1 以上</param>
        /// <param name="card">もとになったカード なければ null</param>
        internal void Heal(Piece target, int amount, Card card)
        {
            int increased = target.Health.PreviewHeal(amount);
            if (increased <= 0)
            {
                return;
            }
            target.Health.Heal(amount);
            var args = new HealedArgs(_board, PlayerOf(target), target, increased, card);
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnHealed(args);
            }
        }

        /// <summary>移動中を知らせる</summary>
        /// <param name="actor">手番のプレイヤー</param>
        /// <param name="mover">動く駒の持ち主</param>
        /// <param name="piece">動く駒</param>
        /// <param name="kind">移動の種類</param>
        /// <param name="square">入ったマス</param>
        private void RaiseMoving(CardPlayer actor, CardPlayer mover, Piece piece, MoveKind kind, BoardPosition square)
        {
            var args = new MovingArgs(_board, actor, mover, piece, kind, square);
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnMoving(args);
            }
        }

        /// <summary>駒を 1 つのマスへ動かす</summary>
        /// <param name="piece">動かす駒</param>
        /// <param name="square">入るマス</param>
        /// <exception cref="InvalidOperationException">入れなかったとき</exception>
        private void Step(Piece piece, BoardPosition square)
        {
            if (!_board.TryMoveTo(piece, square))
            {
                throw new InvalidOperationException("移動の途中か行き先のマスに入れない (行けることを確かめてから動かす): " + square);
            }
        }

        /// <summary>どちらかのプレイヤーを返す 罠の持ち主からダメージを与える人を引くのに使う</summary>
        /// <param name="side">どちらのプレイヤーか</param>
        /// <returns>そのプレイヤー</returns>
        internal CardPlayer GetPlayer(PlayerSide side)
        {
            return side == _player1.Side ? _player1 : _player2;
        }

        /// <summary>駒の持ち主のプレイヤーを返す</summary>
        /// <param name="piece">駒</param>
        /// <returns>持ち主</returns>
        private CardPlayer PlayerOf(Piece piece)
        {
            return piece.Owner == _player1.Side ? _player1 : _player2;
        }

        /// <summary>相手のプレイヤーを返す</summary>
        /// <param name="player">どちらかのプレイヤー</param>
        /// <returns>もう一方のプレイヤー</returns>
        private CardPlayer OpponentOf(CardPlayer player)
        {
            return ReferenceEquals(player, _player1) ? _player2 : _player1;
        }
    }
}
