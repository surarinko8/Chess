using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Timings;
using NUnit.Framework;
using static Chess.Core.Tests.Cards.LastingEffectMatches;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// 試合の中の数でダメージが決まる攻撃カード (仕様書「カード一覧」、#120) の値・範囲・ダメージのテスト
    /// 数える欄そのものは ForwardDiagonalStepCountTests と EffectTimingTests (回復した回数) で確かめる
    /// </summary>
    public class CountAttackCardTests
    {
        /// <summary>体力の最大 (20)</summary>
        private static readonly int Max = LastingEffectMatches.Config.MaxHealth;

        /// <summary>行軍の刻み目</summary>
        private static Card MarchTally => CardCatalog.Get(CardCatalog.PawnMarchTally);

        /// <summary>祈りの数珠</summary>
        private static Card Litany => CardCatalog.Get(CardCatalog.BishopLitany);

        /// <summary>霧の刃</summary>
        private static Card FogBlade => CardCatalog.Get(CardCatalog.QueenFogBlade);

        /// <summary>鎖の一閃</summary>
        private static Card ChainLash => CardCatalog.Get(CardCatalog.QueenChainLash);

        /// <summary>浪費の報い</summary>
        private static Card SpentGold => CardCatalog.Get(CardCatalog.QueenSpentGold);

        /// <summary>足音の代償</summary>
        private static Card TollOfSteps => CardCatalog.Get(CardCatalog.QueenTollOfSteps);

        /// <summary>縦・横・斜めの 8 方向の 1 歩</summary>
        private static readonly (int F, int R)[] EightSteps = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

        /// <summary>村の井戸 (体力を 2 回復) 回復した回数を増やすのに使う</summary>
        private static Card Well => CardCatalog.Get(CardCatalog.CommonVillageWell);

        /// <summary>行軍の太鼓 (斜め前へ 1 マス進み、1 枚引く) 斜め前に動いた回数を増やすのに使う</summary>
        private static Card WarDrum => CardCatalog.Get(CardCatalog.PawnWarDrum);

        /// <summary>ダメージを与えるとき・受けるときの量を記録する処理</summary>
        private sealed class DamageLogRule : TimingRule
        {
            /// <summary>"Deal 量" / "Take 量" の記録</summary>
            public readonly List<string> Log = new List<string>();

            /// <summary>与えるときの量を記録する</summary>
            public override void OnDealDamage(DamageArgs args) => Log.Add("Deal " + args.Amount);

            /// <summary>受けるときの量を記録する</summary>
            public override void OnTakeDamage(DamageArgs args) => Log.Add("Take " + args.Amount);
        }

        /// <summary>範囲のマスを求める</summary>
        private static List<BoardPosition> Positions(AttackRange range, CardContext context)
        {
            var results = new List<BoardPosition>();
            range.GetPositions(context, results);
            return results;
        }

        /// <summary>
        /// 1P の手札に card がなければ、引けるまで引く コストが足りなくなったら、相手と 1 回ずつ手番を終えて続ける
        /// </summary>
        private static void EnsureInHand(Match<Card> match, Card card)
        {
            var player = match.GetPlayer(PlayerSide.Player1);
            while (!player.Hand.Contains(card))
            {
                var result = match.TryDraw(PlayerSide.Player1);
                if (result == MatchActionResult.NotEnoughCost)
                {
                    SkipRound(match);
                    continue;
                }
                Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            }
        }

        /// <summary>
        /// 1P が行き先を選んで使うカード card を、行き先ごとに 1 枚ずつ使う 手札になければ引き、コストが足りなくなったら相手と 1 回ずつ手番を終えて続ける
        /// </summary>
        private static void UseAlong(Match<Card> match, Card card, IEnumerable<(int X, int Y)> path)
        {
            foreach (var (x, y) in path)
            {
                EnsureInHand(match, card);
                var result = match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(x, y));
                if (result == MatchActionResult.NotEnoughCost)
                {
                    SkipRound(match);
                    result = match.TryUseCard(PlayerSide.Player1, card, new BoardPosition(x, y));
                }
                Assert.That(result, Is.EqualTo(MatchActionResult.Success), "(" + x + ", " + y + ")");
            }
        }

        // ---- 値と範囲 ----

        [TestCase(CardCatalog.PawnMarchTally, "行軍の刻み目", 3, DeckType.Pawn, false)]
        [TestCase(CardCatalog.BishopLitany, "祈りの数珠", 3, DeckType.Bishop, false)]
        [TestCase(CardCatalog.QueenChainLash, "鎖の一閃", 3, DeckType.Queen, true)]
        [TestCase(CardCatalog.QueenFogBlade, "霧の刃", 3, DeckType.Queen, false)]
        [TestCase(CardCatalog.QueenSpentGold, "浪費の報い", 3, DeckType.Queen, false)]
        [TestCase(CardCatalog.QueenTollOfSteps, "足音の代償", 4, DeckType.Queen, false)]
        public void 仕様書の名前とコストとデッキタイプを持ち_自分の駒には当たらない(string id, string name, int cost, DeckType deckType, bool usesDestination)
        {
            var card = (AttackCard)CardCatalog.Get(id);

            Assert.That(card.Name, Is.EqualTo(name));
            Assert.That(card.Kind, Is.EqualTo(CardKind.Attack));
            Assert.That(card.Cost, Is.EqualTo(cost));
            Assert.That(card.DeckType, Is.EqualTo(deckType));
            Assert.That(card.FriendlyFire, Is.False);
            Assert.That(card.UsesDestination, Is.EqualTo(usesDestination));
            Assert.That(CardCatalog.Get(id), Is.SameAs(card));
        }

        [Test]
        public void 行軍の刻み目の範囲は前方1マスの横3マス()
        {
            AssertRange(MarchTally, new[] { new RangeOffset(1, -1), new RangeOffset(1, 0), new RangeOffset(1, 1) });
        }

        [Test]
        public void 祈りの数珠の範囲は斜め4方向へ2マスずつの8マス()
        {
            var offsets = new List<RangeOffset>();
            foreach (var (f, r) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
            {
                offsets.Add(new RangeOffset(f, r));
                offsets.Add(new RangeOffset(f * 2, r * 2));
            }
            AssertRange(Litany, offsets);
        }

        [Test]
        public void 霧の刃の範囲は8方向の2マス目の8マス()
        {
            var offsets = new List<RangeOffset>();
            foreach (var (f, r) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) })
            {
                offsets.Add(new RangeOffset(f * 2, r * 2));
            }
            AssertRange(FogBlade, offsets);
        }

        [TestCase(CardCatalog.QueenSpentGold)]
        [TestCase(CardCatalog.QueenTollOfSteps)]
        public void 浪費の報いと足音の代償の範囲は8方向の盤の端まで(string id)
        {
            var directions = new List<RangeOffset>();
            foreach (var (f, r) in EightSteps)
            {
                directions.Add(new RangeOffset(f, r));
            }
            AssertRange(CardCatalog.Get(id), new RayRange(directions));
        }

        /// <summary>カードの範囲が、1P と 2P のどちらが使っても相対位置の一覧と同じ形になることを確かめる</summary>
        private static void AssertRange(Card card, IEnumerable<RangeOffset> offsets)
        {
            AssertRange(card, new RelativeRange(offsets));
        }

        /// <summary>カードの範囲が、1P と 2P のどちらが使っても比べる範囲と同じマスになることを確かめる</summary>
        private static void AssertRange(Card card, AttackRange expected)
        {
            var board = new GameBoard(LastingEffectMatches.Config);
            var p1 = new Piece(PieceKind.King, PlayerSide.Player1, LastingEffectMatches.Config);
            var p2 = new Piece(PieceKind.King, PlayerSide.Player2, LastingEffectMatches.Config);
            board.Place(p1, new BoardPosition(3, 3));
            board.Place(p2, new BoardPosition(4, 4));
            foreach (var user in new[] { p1, p2 })
            {
                var context = new CardContext(user, board);
                var range = ((AttackCard)card).Range;
                Assert.That(Positions(range, context), Is.EquivalentTo(Positions(expected, context)), user.Owner.ToString());
            }
        }

        // ---- 行軍の刻み目 ----

        [Test]
        public void 行軍の刻み目のダメージは斜め前に1マス動いた回数と同じ()
        {
            var match = Start(PieceKind.Pawn, (3, 1), PieceKind.King, (4, 3), new[] { MarchTally, WarDrum }, new Card[0]);
            Assert.That(match.TryUseCard(PlayerSide.Player1, WarDrum, new BoardPosition(4, 2)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.TryUseCard(PlayerSide.Player1, MarchTally), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 1));
        }

        [Test]
        public void 行軍の刻み目は回数が0なら当たってもダメージを与えず_使えてコストを払う()
        {
            var match = Start(PieceKind.Pawn, (3, 1), PieceKind.King, (3, 2), new[] { MarchTally }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, MarchTally), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 3));
        }

        [Test]
        public void 行軍の刻み目のダメージは最大8()
        {
            // ポーンを斜めの抜け道で斜め前と斜め後ろへ交互に動かし、斜め前に 9 回動く 山札は末尾から引くので、抜け道 17 枚のあとに行軍の刻み目を引く
            var hiddenPath = CardCatalog.Get(CardCatalog.CommonHiddenPath);
            var deck = new List<Card> { MarchTally };
            for (var i = 0; i < 17; i++)
            {
                deck.Add(hiddenPath);
            }
            var match = Start(PieceKind.Pawn, (3, 1), PieceKind.King, (4, 3), deck, new Card[0]);
            var path = new List<(int, int)>();
            for (var i = 0; i < 8; i++)
            {
                path.AddRange(new[] { (4, 2), (3, 1) });
            }
            path.Add((4, 2));
            UseAlong(match, hiddenPath, path);
            EnsureInHand(match, MarchTally);
            SkipRound(match);
            Assert.That(match.GetPlayer(PlayerSide.Player1).ForwardDiagonalSteps, Is.EqualTo(9));

            Assert.That(match.TryUseCard(PlayerSide.Player1, MarchTally), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 8));
        }

        // ---- 祈りの数珠 ----

        [Test]
        public void 祈りの数珠のダメージは自分の駒が回復した回数と同じ()
        {
            var match = Start(PieceKind.Bishop, (3, 3), PieceKind.King, (5, 5), new[] { Litany, Well, Well }, new Card[0]);
            match.GetPlayer(PlayerSide.Player1).Piece.Health.Damage(5);
            match.TryUseCard(PlayerSide.Player1, Well);
            match.TryUseCard(PlayerSide.Player1, Well);
            Assert.That(match.GetPlayer(PlayerSide.Player1).HealCount, Is.EqualTo(2));

            Assert.That(match.TryUseCard(PlayerSide.Player1, Litany), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 2));
        }

        [Test]
        public void 祈りの数珠のダメージは最大6()
        {
            // 山札は末尾から引くので、村の井戸 7 枚を先に引き、8 枚目に祈りの数珠を引く
            var deck = new List<Card> { Litany };
            for (var i = 0; i < 7; i++)
            {
                deck.Add(Well);
            }
            var match = Start(PieceKind.Bishop, (3, 3), PieceKind.King, (5, 5), deck, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            player.Piece.Health.Damage(15);
            // 1 手番目: 3 枚使い、2 枚引いて使う (コスト 3 + 1 + 1 + 2 + 1 = 8)
            for (var i = 0; i < 3; i++)
            {
                Assert.That(match.TryUseCard(PlayerSide.Player1, Well), Is.EqualTo(MatchActionResult.Success));
            }
            for (var i = 0; i < 2; i++)
            {
                Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.Success));
                Assert.That(match.TryUseCard(PlayerSide.Player1, Well), Is.EqualTo(MatchActionResult.Success));
            }
            SkipRound(match);
            // 2 手番目: 2 枚引いて使い、祈りの数珠を引いて使う (コスト 1 + 1 + 2 + 1 + 2 + 3 = 10)
            for (var i = 0; i < 2; i++)
            {
                Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.Success));
                Assert.That(match.TryUseCard(PlayerSide.Player1, Well), Is.EqualTo(MatchActionResult.Success));
            }
            Assert.That(player.HealCount, Is.EqualTo(7));
            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.TryUseCard(PlayerSide.Player1, Litany), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 6));
        }

        [Test]
        public void 祈りの数珠は回復した回数が0なら当たってもダメージを与えない()
        {
            var match = Start(PieceKind.Bishop, (3, 3), PieceKind.King, (5, 5), new[] { Litany }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, Litany), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max));
        }

        // ---- 元のダメージが 0 の攻撃と「次の攻撃 +2」 ----

        [Test]
        public void 元のダメージが0の攻撃にも大弩の巻き上げの2が効く()
        {
            // 0 + 2 = 2 (ユーザーの判断、2026-12-30)
            var ballista = CardCatalog.Get(CardCatalog.RookBallista);
            var match = Start(PieceKind.Bishop, (3, 3), PieceKind.King, (5, 5), new[] { Litany, ballista }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, ballista);

            Assert.That(match.TryUseCard(PlayerSide.Player1, Litany), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 2));
            Assert.That(match.GetPlayer(PlayerSide.Player1).LastingEffects.AttackDamageBonus, Is.EqualTo(0));
        }

        [Test]
        public void 元のダメージが0の攻撃にも騎士の挑戦状の2が効く()
        {
            // (3, 3) から見て相手 (5, 4) は L 字の位置で、祈りの数珠の斜めの範囲の外
            // 挑戦状を使ったあと、相手が斜め隣になるよう (4, 3) へ動く (L 字と斜めはマスの色が違うので、ビショップでは両方を満たせずキングで確かめる)
            var gauntlet = CardCatalog.Get(CardCatalog.KnightGauntlet);
            var match = Start(PieceKind.King, (3, 3), PieceKind.King, (5, 4), new[] { Litany, gauntlet }, new Card[0]);
            Assert.That(match.TryUseCard(PlayerSide.Player1, gauntlet), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player1).LastingEffects.AttackDamageBonus, Is.EqualTo(2));
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(4, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.TryUseCard(PlayerSide.Player1, Litany), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 2));
        }

        [Test]
        public void 元のダメージが0の攻撃もダメージを与えるときと受けるときを通る()
        {
            var log = new DamageLogRule();
            var match = Start(PieceKind.Bishop, (3, 3), PieceKind.King, (5, 5), new[] { Litany }, new Card[0], rules: new TimingRule[] { log });

            match.TryUseCard(PlayerSide.Player1, Litany);

            Assert.That(log.Log, Is.EqualTo(new[] { "Deal 0", "Take 0" }));
            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max));
        }

        // ---- 霧の刃 ----

        [Test]
        public void 霧の刃は相手の手札が4枚ならダメージ2()
        {
            // 後攻の 2P は最初に 4 枚引く
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (5, 5), new[] { FogBlade }, new Card[0]);
            Assert.That(match.GetPlayer(PlayerSide.Player2).HandCount, Is.EqualTo(4));

            Assert.That(match.TryUseCard(PlayerSide.Player1, FogBlade), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 2));
        }

        [Test]
        public void 霧の刃は相手の手札が3枚以下ならダメージ4()
        {
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (5, 5), new[] { FogBlade }, new Card[0]);
            match.EndTurn(PlayerSide.Player1);
            // 2P は仮の札 (コスト 0、何もしない) を 1 枚使って手札を 3 枚にする
            Assert.That(match.TryUseCard(PlayerSide.Player2, CardEffectTests.Filler), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);
            Assert.That(match.GetPlayer(PlayerSide.Player2).HandCount, Is.EqualTo(3));

            Assert.That(match.TryUseCard(PlayerSide.Player1, FogBlade), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 4));
        }

        [Test]
        public void 霧の刃は1マス目には当たらない()
        {
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (4, 4), new[] { FogBlade }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, FogBlade), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max));
        }

        // ---- 鎖の一閃 ----

        [Test]
        public void 鎖の一閃の候補は8方向それぞれの隣のマス()
        {
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (7, 0), new[] { ChainLash }, new Card[0]);
            var results = new List<BoardPosition>();

            match.GetCardDestinations(ChainLash, results);

            var expected = new List<BoardPosition>();
            foreach (var (dx, dy) in EightSteps)
            {
                expected.Add(new BoardPosition(3 + dx, 3 + dy));
            }
            Assert.That(results, Is.EquivalentTo(expected));
        }

        [Test]
        public void 鎖の一閃の候補は盤の上にある方向だけ()
        {
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (7, 7), new[] { ChainLash }, new Card[0]);
            var results = new List<BoardPosition>();

            match.GetCardDestinations(ChainLash, results);

            Assert.That(results, Is.EquivalentTo(new[] { new BoardPosition(0, 1), new BoardPosition(1, 0), new BoardPosition(1, 1) }));
        }

        [Test]
        public void 鎖の一閃は選んだマスの向きへ盤の端まで攻撃する()
        {
            // 範囲を確かめるため、選ばなかった向きの (2, 2) には当たらないことも見る
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (7, 7), new[] { ChainLash }, new Card[0]);
            var context = new CardContext(ChainLash, match.GetPlayer(PlayerSide.Player1), match.GetPlayer(PlayerSide.Player2), match.Board, new BoardPosition(4, 4));
            Assert.That(Positions(((AttackCard)ChainLash).Range, context),
                Is.EquivalentTo(new[] { new BoardPosition(4, 4), new BoardPosition(5, 5), new BoardPosition(6, 6), new BoardPosition(7, 7) }));

            Assert.That(match.TryUseCard(PlayerSide.Player1, ChainLash, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.Success));

            // 試合の最初の手番は直前の相手の手番がないので「何もしなかった」とみなし +3 (ユーザーの判断、#120)
            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 6));
        }

        [Test]
        public void 鎖の一閃は選ばなかった向きには当たらない()
        {
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (1, 1), new[] { ChainLash }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, ChainLash, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max));
        }

        [Test]
        public void 鎖の一閃は方向を選ぶ前の試合の場面では使える()
        {
            // 画面は方向を選ぶ前の場面で使えるカードを見分ける (移動補助カードと同じく「候補が 1 つでもあるか」)
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (7, 7), new[] { ChainLash }, new Card[0]);
            var context = new CardContext(ChainLash, match.GetPlayer(PlayerSide.Player1), match.GetPlayer(PlayerSide.Player2), match.Board);

            Assert.That(ChainLash.CanApply(context), Is.True);
        }

        [Test]
        public void 鎖の一閃は盤に置いていない駒の場面では候補がなく使えない()
        {
            var board = new GameBoard(LastingEffectMatches.Config);
            var context = new CardContext(new Piece(PieceKind.Queen, PlayerSide.Player1, LastingEffectMatches.Config), board);
            var results = new List<BoardPosition> { new BoardPosition(0, 0) };

            ChainLash.GetDestinations(context, results);

            Assert.That(results, Is.Empty);
            Assert.That(ChainLash.CanApply(context), Is.False);
        }

        [Test]
        public void 鎖の一閃は候補にないマスを選ぶと_マスを選ばずに使うと使えない()
        {
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (7, 7), new[] { ChainLash }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, ChainLash, new BoardPosition(5, 5)), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryUseCard(PlayerSide.Player1, ChainLash), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost));
            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max));
        }

        [Test]
        public void 鎖の一閃は相手が直前の手番に通常の移動をしていればダメージ3()
        {
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (6, 7), new[] { ChainLash }, new Card[0]);
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryMove(PlayerSide.Player2, Direction.Down), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, ChainLash, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 3));
        }

        [Test]
        public void 鎖の一閃は相手がカードでしか動いていなければダメージ6()
        {
            var hiddenPath = CardCatalog.Get(CardCatalog.CommonHiddenPath);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (5, 7), new[] { ChainLash }, new[] { hiddenPath });
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player2, hiddenPath, new BoardPosition(6, 6)), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, ChainLash, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 6));
        }

        [Test]
        public void 鎖の一閃は二Pが使うと二Pから見た向きで当たる()
        {
            // 2P の (3, 6) から (3, 5) を選ぶと、盤の下向きの縦一列 (1P の (3, 1) を含む) に当たる 1P は直前の手番に動いていないので +3
            var match = Start(PieceKind.King, (3, 1), PieceKind.Queen, (3, 6), new Card[0], new[] { ChainLash });
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player2, ChainLash, new BoardPosition(3, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current, Is.EqualTo(Max - 6));
        }

        // ---- 浪費の報い ----

        [Test]
        public void 浪費の報いのダメージは直前の相手の手番に相手がカードとドローで使ったコスト()
        {
            // 2P は 1 枚引き (1)、村の井戸を使い (1)、移動する (1、移動のコストは数えない)
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (3, 7), new[] { SpentGold }, new[] { Well });
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryDraw(PlayerSide.Player2), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player2, Well), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryMove(PlayerSide.Player2, Direction.Down), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, SpentGold), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 2));
        }

        [Test]
        public void 浪費の報いのダメージは最大5()
        {
            // 2P は仮の札 3 枚 (コスト 0) で手札を空け、3 枚引き (1 + 2 + 2)、村の井戸を使う (1) 合わせて 6
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (3, 6), new[] { SpentGold }, new[] { Well });
            match.EndTurn(PlayerSide.Player1);
            for (var i = 0; i < 3; i++)
            {
                Assert.That(match.TryUseCard(PlayerSide.Player2, CardEffectTests.Filler), Is.EqualTo(MatchActionResult.Success));
            }
            for (var i = 0; i < 3; i++)
            {
                Assert.That(match.TryDraw(PlayerSide.Player2), Is.EqualTo(MatchActionResult.Success));
            }
            Assert.That(match.TryUseCard(PlayerSide.Player2, Well), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player2).CardAndDrawCostThisTurn, Is.EqualTo(6));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, SpentGold), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 5));
        }

        [Test]
        public void 浪費の報いは試合の最初の手番ではダメージ0()
        {
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (3, 6), new[] { SpentGold }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, SpentGold), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max));
        }

        // ---- 足音の代償 ----

        [Test]
        public void 足音の代償のダメージは直前の相手の手番に相手が移動で使ったコスト()
        {
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (3, 7), new[] { TollOfSteps }, new Card[0]);
            match.EndTurn(PlayerSide.Player1);
            match.TryMove(PlayerSide.Player2, Direction.Down);
            match.TryMove(PlayerSide.Player2, Direction.Down);
            match.TryDraw(PlayerSide.Player2);
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, TollOfSteps), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 2));
        }

        [Test]
        public void 足音の代償は鉛の足枷で増えたコストも数え_最大5()
        {
            // 足枷がかかった 2P は 1 マスにつき 2 で 3 回動く (合わせて 6)
            var shackle = CardCatalog.Get(CardCatalog.QueenLeadShackle);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (3, 6), new[] { TollOfSteps, shackle }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, shackle);
            match.EndTurn(PlayerSide.Player1);
            foreach (var (x, y) in new[] { (2, 6), (2, 5), (1, 5) })
            {
                Assert.That(match.TryMoveTo(PlayerSide.Player2, new BoardPosition(x, y)), Is.EqualTo(MatchActionResult.Success));
            }
            Assert.That(match.GetPlayer(PlayerSide.Player2).MoveCostThisTurn, Is.EqualTo(6));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, TollOfSteps), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 5));
        }

        [Test]
        public void 足音の代償は試合の最初の手番ではダメージ0()
        {
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (3, 6), new[] { TollOfSteps }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, TollOfSteps), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max));
        }

        [Test]
        public void 足音の代償はカードによる移動を数えない()
        {
            var ruts = CardCatalog.Get(CardCatalog.RookIronRuts);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (3, 7), new[] { TollOfSteps }, new[] { ruts });
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player2, ruts, new BoardPosition(3, 5)), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, TollOfSteps), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max));
        }
    }
}
