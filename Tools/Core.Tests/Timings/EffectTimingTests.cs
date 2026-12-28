using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Moves;
using Chess.Core.Pieces;
using Chess.Core.Timings;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Timings
{
    /// <summary>
    /// カードの効果が働くタイミング (docs/decisions/0025、#115) を試合が決まった場所で決まった順に呼ぶこと、
    /// タイミングの処理が量を変えたり断ったりできることのテスト
    /// </summary>
    public class EffectTimingTests
    {
        /// <summary>
        /// タイミングごとに差し込む処理を、テストから委譲で決められる処理
        /// 呼ばれたことを共有の記録に「名前:タイミング 詳細」の形で書く
        /// </summary>
        private sealed class TestRule : TimingRule
        {
            /// <summary>呼ばれた順の記録 複数の処理で共有する</summary>
            private readonly List<string> _log;

            /// <summary>記録に付ける名前 空なら付けない</summary>
            private readonly string _name;

            public Action<TurnTimingArgs> TurnStart;
            public Action<MoveStartArgs> MoveStart;
            public Action<MovingArgs> Moving;
            public Action<DrawArgs> Draw;
            public Action<CardUseArgs> CardUse;
            public Action<DamageArgs> DealDamage;
            public Action<DamageArgs> TakeDamage;
            public Action<HealedArgs> Healed;

            public TestRule(List<string> log, string name = "")
            {
                _log = log;
                _name = name;
            }

            private void Log(EffectTiming timing, string detail = "")
            {
                var prefix = _name.Length == 0 ? "" : _name + ":";
                _log.Add(prefix + timing + (detail.Length == 0 ? "" : " " + detail));
            }

            public override void OnMatchStart(MatchTimingArgs args)
            {
                Log(EffectTiming.MatchStart);
            }

            public override void OnTurnStart(TurnTimingArgs args)
            {
                Log(EffectTiming.TurnStart, args.Player.Side + " " + args.TurnNumber);
                TurnStart?.Invoke(args);
            }

            public override void OnMoveStart(MoveStartArgs args)
            {
                Log(EffectTiming.MoveStart, args.Kind + " " + args.From + "->" + args.Destination + " " + args.Cost);
                MoveStart?.Invoke(args);
            }

            public override void OnMoving(MovingArgs args)
            {
                Log(EffectTiming.Moving, args.Square.ToString());
                Moving?.Invoke(args);
            }

            public override void OnMoveEnd(MoveEndArgs args)
            {
                Log(EffectTiming.MoveEnd, args.Kind + " " + args.From + "->" + args.Destination + " " + args.PaidCost);
            }

            public override void OnDraw(DrawArgs args)
            {
                Log(EffectTiming.Draw, args.Kind.ToString());
                Draw?.Invoke(args);
            }

            public override void OnCardUse(CardUseArgs args)
            {
                Log(EffectTiming.CardUse, args.Card.Name);
                CardUse?.Invoke(args);
            }

            public override void OnCardEffectEnd(CardEffectEndArgs args)
            {
                Log(EffectTiming.CardEffectEnd, args.Card.Name);
            }

            public override void OnDealDamage(DamageArgs args)
            {
                Log(EffectTiming.DealDamage, args.Source.Side + "->" + args.Target.Side + " " + args.Amount);
                DealDamage?.Invoke(args);
            }

            public override void OnTakeDamage(DamageArgs args)
            {
                Log(EffectTiming.TakeDamage, args.Source.Side + "->" + args.Target.Side + " " + args.Amount);
                TakeDamage?.Invoke(args);
            }

            public override void OnHealed(HealedArgs args)
            {
                Log(EffectTiming.Healed, args.Player.Side + " " + args.Amount);
                Healed?.Invoke(args);
            }

            public override void OnTurnEnd(TurnTimingArgs args)
            {
                Log(EffectTiming.TurnEnd, args.Player.Side + " " + args.TurnNumber);
            }

            public override void OnMatchEnd(MatchEndArgs args)
            {
                Log(EffectTiming.MatchEnd, args.Result.Outcome.ToString());
            }
        }

        /// <summary>1 ターンに使えるコスト 移動・ドロー・カードを何回か試せる量</summary>
        private const int TurnCostAmount = 10;

        private Piece _piece1;
        private Piece _piece2;
        private GameBoard _board;
        private List<string> _log;

        /// <summary>
        /// 1P の駒を (3, 0)、2P の駒 (クイーン) を (3, 7) に置き、1P が先攻の試合を作って始める
        /// 両者の山札は <paramref name="card"/> を 30 枚並べたもの 手札はすべてこのカードになる
        /// </summary>
        private Match<Card> MakeStarted(Card card, PieceKind kind1 = PieceKind.Rook, int turnLimit = 15, params TimingRule[] rules)
        {
            var config = new GameConfig(8, 8, 20, turnLimit, false);
            _board = new GameBoard(config);
            _piece1 = new Piece(kind1, PlayerSide.Player1, config);
            _piece2 = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            _board.Place(_piece1, new BoardPosition(3, 0));
            _board.Place(_piece2, new BoardPosition(3, 7));
            var match = new Match<Card>(
                config, _board, _piece1, _piece2,
                new DeckPile<Card>(Enumerable.Repeat(card, 30), new Random(1)),
                new DeckPile<Card>(Enumerable.Repeat(card, 30), new Random(2)),
                new FixedCostSupply(TurnCostAmount), PlayerSide.Player1, rules);
            match.Start();
            return match;
        }

        /// <summary>記録用の処理を 1 つ足して試合を始め、開始までの記録を消す</summary>
        private Match<Card> MakeRecorded(Card card, out TestRule rule, PieceKind kind1 = PieceKind.Rook, int turnLimit = 15)
        {
            _log = new List<string>();
            rule = new TestRule(_log);
            var match = MakeStarted(card, kind1, turnLimit, rule);
            _log.Clear();
            return match;
        }

        /// <summary>部品を並べたコスト cost の特殊カード</summary>
        private static Card MakeCard(string name, int cost, params CardEffect[] effects)
        {
            return new SpecialCard(name, cost, DeckType.Common, effects);
        }

        /// <summary>盤のすべてのマスを範囲にし、相手の駒だけに当たる攻撃の部品</summary>
        private static AttackEffect AttackAll(int damage)
        {
            var all = new List<BoardPosition>();
            for (int x = 0; x < 8; x++)
            {
                for (int y = 0; y < 8; y++)
                {
                    all.Add(new BoardPosition(x, y));
                }
            }
            return new AttackEffect(new AbsoluteRange(all), damage, false);
        }

        /// <summary>何もしないカード 回復の部品を持つが、満タンでも使える</summary>
        private static Card Filler() => MakeCard("仮", 1, new HealEffect(1));

        // ---- 試合の開始と手番の交代 ----

        [Test]
        public void 開始_試合開始時のあとに先攻のターン開始時を呼ぶ()
        {
            var log = new List<string>();
            var rule = new TestRule(log);
            MakeStarted(Filler(), rules: rule);

            Assert.That(log, Is.EqualTo(new[] { "MatchStart", "TurnStart Player1 1" }));
        }

        [Test]
        public void 開始_最初の手札を配るときはドロー時を呼ばない()
        {
            var log = new List<string>();
            MakeStarted(Filler(), rules: new TestRule(log));

            Assert.That(log.Any(l => l.StartsWith("Draw")), Is.False);
        }

        [Test]
        public void ターン開始時_コストの補充のあとに呼ぶ()
        {
            var log = new List<string>();
            var costs = new List<int>();
            var rule = new TestRule(log) { TurnStart = a => costs.Add(a.Player.RemainingCost) };
            var match = MakeStarted(Filler(), rules: rule);
            match.EndTurn(PlayerSide.Player1);

            Assert.That(costs, Is.EqualTo(new[] { TurnCostAmount, TurnCostAmount }));
        }

        [Test]
        public void 手番の交代_ターン終了時のあとに相手のターン開始時を呼ぶ()
        {
            var match = MakeRecorded(Filler(), out _);

            match.EndTurn(PlayerSide.Player1);

            Assert.That(_log, Is.EqualTo(new[] { "TurnEnd Player1 1", "TurnStart Player2 1" }));
        }

        [Test]
        public void 試合終了_打ち切りのときは最後のターン終了時のあとに1回だけ呼び_次のターン開始時は呼ばない()
        {
            var match = MakeRecorded(Filler(), out _, turnLimit: 1);

            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);
            match.EndTurn(PlayerSide.Player1);

            Assert.That(_log, Is.EqualTo(new[]
            {
                "TurnEnd Player1 1", "TurnStart Player2 1", "TurnEnd Player2 1", "MatchEnd Draw",
            }));
        }

        [Test]
        public void 試合終了_ダメージで体力が0になったらカード効果適用終了時のあとに1回だけ呼ぶ()
        {
            var card = MakeCard("大砲", 1, AttackAll(20));
            var match = MakeRecorded(card, out _);

            match.TryUseCard(PlayerSide.Player1, card);
            var after = match.EndTurn(PlayerSide.Player1);

            Assert.That(after, Is.EqualTo(MatchActionResult.MatchOver));
            Assert.That(_log, Is.EqualTo(new[]
            {
                "CardUse 大砲", "DealDamage Player1->Player2 20", "TakeDamage Player1->Player2 20", "CardEffectEnd 大砲",
                "MatchEnd Player1Won",
            }));
        }

        // ---- 移動 ----

        [Test]
        public void 移動_移動開始時から移動中を1マスごとに呼び移動終了時で終わる()
        {
            var positions = new List<BoardPosition>();
            var match = MakeRecorded(Filler(), out var rule);
            rule.Moving = a =>
            {
                // 移動中の処理からは、駒がそのマスにいるように見える
                _board.TryGetPosition(a.Piece, out var p);
                positions.Add(p);
            };

            var result = match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 3));

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(_log, Is.EqualTo(new[]
            {
                "MoveStart Normal (3, 0)->(3, 3) 3",
                "Moving (3, 1)", "Moving (3, 2)", "Moving (3, 3)",
                "MoveEnd Normal (3, 0)->(3, 3) 3",
            }));
            Assert.That(positions, Is.EqualTo(new[] { new BoardPosition(3, 1), new BoardPosition(3, 2), new BoardPosition(3, 3) }));
        }

        [Test]
        public void 移動_ナイトの飛び越える移動は止まるマスだけ移動中を呼ぶ()
        {
            var match = MakeRecorded(Filler(), out _, PieceKind.Knight);

            var result = match.TryMoveTo(PlayerSide.Player1, new BoardPosition(4, 2));

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(_log, Is.EqualTo(new[]
            {
                "MoveStart Normal (3, 0)->(4, 2) 2", "Moving (4, 2)", "MoveEnd Normal (3, 0)->(4, 2) 2",
            }));
        }

        [Test]
        public void 移動_移動開始時にコストを変えると払う量と動けるマスが変わる()
        {
            var match = MakeRecorded(Filler(), out var rule);
            rule.MoveStart = a => a.Cost *= 2;

            var options = new List<MoveOption>();
            match.GetMoveOptions(options);
            var movable = new List<BoardPosition>();
            match.GetMovablePositions(movable);

            // ルークの上方向は (3, 1) から (3, 6) まで 6 マス 1 マスにつき 2 になり、12 の (3, 6) は払えない
            Assert.That(options, Does.Contain(new MoveOption(new BoardPosition(3, 6), 12)));
            Assert.That(movable, Does.Contain(new BoardPosition(3, 5)));
            Assert.That(movable, Does.Not.Contain(new BoardPosition(3, 6)));

            match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 3));

            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(TurnCostAmount - 6));
            Assert.That(_log.Last(), Is.EqualTo("MoveEnd Normal (3, 0)->(3, 3) 6"));
        }

        [Test]
        public void 移動_移動開始時に断ると盤もコストも変わらず動けるマスからも外れる()
        {
            var match = MakeRecorded(Filler(), out var rule);
            rule.MoveStart = a =>
            {
                if (a.Destination == new BoardPosition(3, 2)) a.Cancel();
            };

            var result = match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 2));
            var movable = new List<BoardPosition>();
            match.GetMovablePositions(movable);

            Assert.That(result, Is.EqualTo(MatchActionResult.CannotMove));
            Assert.That(_board.TryGetPosition(_piece1, out var p) && p == new BoardPosition(3, 0), Is.True);
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(TurnCostAmount));
            Assert.That(_log.Any(l => l.StartsWith("Moving") || l.StartsWith("MoveEnd")), Is.False);
            Assert.That(movable, Does.Not.Contain(new BoardPosition(3, 2)));
            Assert.That(movable, Does.Contain(new BoardPosition(3, 3)));
        }

        [Test]
        public void 移動_移動開始時にコストを下げても0より下にならない()
        {
            var match = MakeRecorded(Filler(), out var rule);
            rule.MoveStart = a => a.Cost -= 5;

            match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 2));

            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(TurnCostAmount));
            Assert.That(_log.Last(), Is.EqualTo("MoveEnd Normal (3, 0)->(3, 2) 0"));
        }

        [Test]
        public void 移動_コストが足りなければ移動中と移動終了時は呼ばない()
        {
            var match = MakeRecorded(Filler(), out var rule);
            rule.MoveStart = a => a.Cost += 20;

            var result = match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 1));

            Assert.That(result, Is.EqualTo(MatchActionResult.NotEnoughCost));
            Assert.That(_log.Any(l => l.StartsWith("Moving") || l.StartsWith("MoveEnd")), Is.False);
        }

        // ---- ドロー ----

        [Test]
        public void ドロー_払う前にコストを変えられ次のドローのコストにも出る()
        {
            var match = MakeRecorded(Filler(), out var rule);
            rule.Draw = a => a.Cost += 1;
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(player.NextDrawCost, Is.EqualTo(GameConfig.Standard.FirstDrawCost + 1));
            _log.Clear();

            var result = match.TryDraw(PlayerSide.Player1);

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCostAmount - (GameConfig.Standard.FirstDrawCost + 1)));
            Assert.That(_log, Is.EqualTo(new[] { "Draw Normal" }));
        }

        [Test]
        public void ドロー_効果で引くときも1枚ごとに呼んで種類で見分けられ_コストの変更は効かない()
        {
            var card = MakeCard("井戸の水", 1, new DrawEffect(2));
            var match = MakeRecorded(card, out var rule);
            rule.Draw = a => a.Cost += 5;
            var player = match.GetPlayer(PlayerSide.Player1);
            var handBefore = player.HandCount;

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_log, Is.EqualTo(new[] { "CardUse 井戸の水", "Draw Effect", "Draw Effect", "CardEffectEnd 井戸の水" }));
            Assert.That(player.HandCount, Is.EqualTo(handBefore - 1 + 2));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCostAmount - 1));
        }

        [Test]
        public void ドロー_手札が上限で引けないときは呼ばない()
        {
            var match = MakeRecorded(Filler(), out _);
            var player = match.GetPlayer(PlayerSide.Player1);
            while (player.HandCount < player.HandLimit)
            {
                match.TryDraw(PlayerSide.Player1);
            }
            _log.Clear();

            var result = match.TryDraw(PlayerSide.Player1);

            Assert.That(result, Is.EqualTo(MatchActionResult.HandFull));
            Assert.That(_log, Is.Empty);
        }

        // ---- カードの使用 ----

        [Test]
        public void カード_カード使用時に払う前にコストを変えられる()
        {
            var card = MakeCard("仮", 2, new HealEffect(1));
            var match = MakeRecorded(card, out var rule);
            rule.CardUse = a => a.Cost += 3;

            var result = match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(TurnCostAmount - 5));
        }

        [Test]
        public void カード_カード使用時に断ると手札もコストも変わらず効果も与えない()
        {
            var card = MakeCard("大砲", 2, AttackAll(3));
            var match = MakeRecorded(card, out var rule);
            rule.CardUse = a => a.Cancel();
            var player = match.GetPlayer(PlayerSide.Player1);
            var handBefore = player.HandCount;

            var result = match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(player.HandCount, Is.EqualTo(handBefore));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCostAmount));
            Assert.That(_piece2.Health.Current, Is.EqualTo(20));
            Assert.That(_log, Is.EqualTo(new[] { "CardUse 大砲" }));
        }

        // ---- ダメージ ----

        [Test]
        public void ダメージ_与えるときと受けるときの順に量を変えられる()
        {
            var card = MakeCard("大砲", 1, AttackAll(3));
            var match = MakeRecorded(card, out var rule);
            rule.DealDamage = a => a.Amount += 2;
            rule.TakeDamage = a => a.Amount -= 1;

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_log, Is.EqualTo(new[]
            {
                "CardUse 大砲", "DealDamage Player1->Player2 3", "TakeDamage Player1->Player2 5", "CardEffectEnd 大砲",
            }));
            Assert.That(_piece2.Health.Current, Is.EqualTo(20 - 4));
        }

        [Test]
        public void ダメージ_減らしても0より下にならず体力は変わらない()
        {
            var card = MakeCard("大砲", 1, AttackAll(3));
            var match = MakeRecorded(card, out var rule);
            rule.TakeDamage = a => a.Amount -= 10;

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_piece2.Health.Current, Is.EqualTo(20));
            Assert.That(_piece2.Health.Lowest, Is.EqualTo(20));
        }

        [Test]
        public void ダメージ_自分へのダメージも与えるときと受けるときの両方を通る()
        {
            var card = MakeCard("狼煙", 0, new SelfDamageEffect(2));
            var match = MakeRecorded(card, out var rule);
            rule.TakeDamage = a => a.Amount -= 1;

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_log, Is.EqualTo(new[]
            {
                "CardUse 狼煙", "DealDamage Player1->Player1 2", "TakeDamage Player1->Player1 2", "CardEffectEnd 狼煙",
            }));
            Assert.That(_piece1.Health.Current, Is.EqualTo(20 - 1));
        }

        [Test]
        public void ダメージ_受ける処理は受けた駒とその持ち主を見られる()
        {
            var card = MakeCard("大砲", 1, AttackAll(3));
            var match = MakeRecorded(card, out var rule);
            Piece seen = null;
            rule.TakeDamage = a => seen = a.TargetPiece;

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(seen, Is.SameAs(_piece2));
        }

        // ---- 回復 ----

        [Test]
        public void 回復_実際に増えたときだけ回復したときを呼び_回数を数える()
        {
            var card = MakeCard("薬草", 1, new HealEffect(2));
            var match = MakeRecorded(card, out _);
            var player = match.GetPlayer(PlayerSide.Player1);
            _piece1.Health.Damage(3);

            match.TryUseCard(PlayerSide.Player1, card); // 17 → 19
            match.TryUseCard(PlayerSide.Player1, card); // 19 → 20 (1 だけ増える)
            match.TryUseCard(PlayerSide.Player1, card); // 満タンなので増えない

            Assert.That(_piece1.Health.Current, Is.EqualTo(20));
            Assert.That(_log.Where(l => l.StartsWith("Healed")), Is.EqualTo(new[] { "Healed Player1 2", "Healed Player1 1" }));
            Assert.That(player.HealCount, Is.EqualTo(2));
            Assert.That(match.GetPlayer(PlayerSide.Player2).HealCount, Is.EqualTo(0));
        }

        [Test]
        public void 回復_回数は試合の始めは0()
        {
            var match = MakeStarted(Filler());

            Assert.That(match.GetPlayer(PlayerSide.Player1).HealCount, Is.EqualTo(0));
            Assert.That(match.GetPlayer(PlayerSide.Player2).HealCount, Is.EqualTo(0));
        }

        // ---- 同じタイミングの複数の処理 ----

        [Test]
        public void 同じタイミング_一覧の順に呼び_量は前の処理が変えた値を次に渡す()
        {
            var card = MakeCard("大砲", 1, AttackAll(3));

            var log = new List<string>();
            var doubleFirst = new TestRule(log, "A") { TakeDamage = a => a.Amount *= 2 };
            var plusSecond = new TestRule(log, "B") { TakeDamage = a => a.Amount += 1 };
            var match = MakeStarted(card, rules: new TimingRule[] { doubleFirst, plusSecond });
            log.Clear();
            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(log.Where(l => l.Contains("TakeDamage")), Is.EqualTo(new[]
            {
                "A:TakeDamage Player1->Player2 3", "B:TakeDamage Player1->Player2 6",
            }));
            Assert.That(_piece2.Health.Current, Is.EqualTo(20 - 7));

            // 並べ替えると結果が変わる (+1 してから 2 倍)
            var plusFirst = new TestRule(new List<string>()) { TakeDamage = a => a.Amount += 1 };
            var doubleSecond = new TestRule(new List<string>()) { TakeDamage = a => a.Amount *= 2 };
            var reversed = MakeStarted(card, rules: new TimingRule[] { plusFirst, doubleSecond });
            reversed.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_piece2.Health.Current, Is.EqualTo(20 - 8));
        }

        [Test]
        public void 同じタイミング_途中で0より下になっても切るのは全部終わってから()
        {
            var card = MakeCard("大砲", 1, AttackAll(3));
            var minus = new TestRule(new List<string>()) { TakeDamage = a => a.Amount -= 10 };
            var plus = new TestRule(new List<string>()) { TakeDamage = a => a.Amount += 10 };
            var match = MakeStarted(card, rules: new TimingRule[] { minus, plus });

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_piece2.Health.Current, Is.EqualTo(20 - 3));
        }

        [Test]
        public void 同じタイミング_既定の処理は足した処理より先に呼ぶ()
        {
            var card = MakeCard("薬草", 1, new HealEffect(2));
            var counts = new List<int>();
            var rule = new TestRule(new List<string>()) { Healed = a => counts.Add(a.Player.HealCount) };
            var match = MakeStarted(card, rules: rule);
            _piece1.Health.Damage(5);

            match.TryUseCard(PlayerSide.Player1, card);

            // 既定の「回復した回数を数える」処理が先に動くので、足した処理からは数えた後の回数が見える
            Assert.That(counts, Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void 作成_足す処理の一覧にnullが入っていれば例外()
        {
            Assert.Throws<ArgumentException>(() => MakeStarted(Filler(), rules: new TimingRule[] { null }));
        }
    }
}
