using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Results;
using Chess.Core.Timings;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Matches
{
    /// <summary>デバッグ用の窓口 (<see cref="MatchDebug"/>、#146、docs/decisions/0039) のテスト</summary>
    public class MatchDebugTests
    {
        /// <summary>Next の結果を決めた値で返す乱数 どちらが白 (先攻) になるかを固定する 0 なら 1P、1 なら 2P が白</summary>
        private sealed class FixedRandom : Random
        {
            /// <summary>Next が返す値</summary>
            private readonly int _value;

            /// <summary>Next が返す値を決めて作る</summary>
            /// <param name="value">Next が返す値</param>
            public FixedRandom(int value)
            {
                _value = value;
            }

            /// <summary>上限にかかわらず決めた値を返す</summary>
            /// <param name="maxValue">使わない</param>
            /// <returns>決めた値</returns>
            public override int Next(int maxValue) => _value;
        }

        /// <summary>番号で見分けるテスト用のカード</summary>
        private sealed class TestCard : SpecialCard
        {
            /// <summary>番号 1P の山札は 1 から、2P の山札は 101 から、山札の外から足すカードは 900 から</summary>
            public int Number { get; }

            /// <summary>番号を決めて、コスト 1 の共通の特殊カードとして作る</summary>
            /// <param name="number">番号</param>
            public TestCard(int number) : base("仮のカード" + number, 1, DeckType.Common)
            {
                Number = number;
            }

            /// <summary>いつでも使える</summary>
            /// <param name="context">場面</param>
            /// <returns>常に true</returns>
            public override bool CanApply(CardContext context) => true;

            /// <summary>効果はない</summary>
            /// <param name="context">場面</param>
            protected override void Apply(CardContext context)
            {
            }
        }

        /// <summary>タイミングが呼ばれた回数を数える処理 デバッグの書き換えがタイミングを通らないことを確かめる</summary>
        private sealed class CountingRule : TimingRule
        {
            /// <summary>試合開始時の回数</summary>
            public int MatchStart;

            /// <summary>ターン開始時の回数</summary>
            public int TurnStart;

            /// <summary>ドロー時の回数</summary>
            public int Draw;

            /// <summary>ダメージを受けたときの回数</summary>
            public int TakeDamage;

            /// <summary>回復したときの回数</summary>
            public int Healed;

            /// <summary>試合終了時の回数</summary>
            public int MatchEnd;

            /// <summary>試合開始時を数える</summary>
            /// <param name="args">使わない</param>
            public override void OnMatchStart(MatchTimingArgs args) => MatchStart++;

            /// <summary>ターン開始時を数える</summary>
            /// <param name="args">使わない</param>
            public override void OnTurnStart(TurnTimingArgs args) => TurnStart++;

            /// <summary>ドロー時を数える</summary>
            /// <param name="args">使わない</param>
            public override void OnDraw(DrawArgs args) => Draw++;

            /// <summary>ダメージを受けたときを数える</summary>
            /// <param name="args">使わない</param>
            public override void OnTakeDamage(DamageArgs args) => TakeDamage++;

            /// <summary>回復したときを数える</summary>
            /// <param name="args">使わない</param>
            public override void OnHealed(HealedArgs args) => Healed++;

            /// <summary>試合終了時を数える</summary>
            /// <param name="args">使わない</param>
            public override void OnMatchEnd(MatchEndArgs args) => MatchEnd++;
        }

        /// <summary>1 ターンのコスト</summary>
        private const int CostPerTurn = 10;

        /// <summary>最後に <see cref="Make"/> で作った試合の、タイミングを数える処理</summary>
        private CountingRule _rule;

        /// <summary>1P が先攻の試合を作る (始めない) 山札は 1P が 1〜30、2P が 101〜130 で、シード固定でシャッフルする</summary>
        /// <param name="kind1">1P の駒の種類 既定はキング (持ち越さない)</param>
        private Match<TestCard> Make(PieceKind kind1 = PieceKind.King)
        {
            var config = new GameConfig(8, 8, 20, 15, false);
            var board = new GameBoard(config);
            var piece1 = new Piece(kind1, PlayerSide.Player1, config);
            var piece2 = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            board.Place(piece1, new BoardPosition(3, 0));
            board.Place(piece2, new BoardPosition(3, 7));
            _rule = new CountingRule();
            return new Match<TestCard>(
                config, board, piece1, piece2,
                new DeckPile<TestCard>(Cards(1, 30), new Random(1)),
                new DeckPile<TestCard>(Cards(101, 30), new Random(2)),
                new FixedCostSupply(CostPerTurn),
                new FixedRandom(0),
                new TimingRule[] { _rule });
        }

        /// <summary>通常の Start で始めた試合を作る</summary>
        private Match<TestCard> MakeStarted()
        {
            var match = Make();
            match.Start();
            return match;
        }

        /// <summary>番号 start から count 枚のカードを作る</summary>
        private static List<TestCard> Cards(int start, int count)
        {
            return Enumerable.Range(start, count).Select(n => new TestCard(n)).ToList();
        }

        /// <summary>手札の番号の並び</summary>
        private static int[] Numbers(IEnumerable<TestCard> hand)
        {
            return hand.Select(c => c.Number).ToArray();
        }

        /// <summary>手番の人が 1 枚引き、引いたカードを返す</summary>
        private static TestCard DrawOne(Match<TestCard> match)
        {
            var player = match.GetPlayer(match.ActivePlayer);
            Assert.That(match.TryDraw(match.ActivePlayer), Is.EqualTo(MatchActionResult.Success));
            return player.Hand[player.Hand.Count - 1];
        }

        // ---- 試合の始めの手札と山札の上 ----

        [Test]
        public void Start_指定がなければ通常のStartと同じ手札と山札で始まる()
        {
            var normal = MakeStarted();
            var empty = Make();
            MatchDebug.Start(empty, new MatchOpening<TestCard>(null, null, null, null));
            var nothing = Make();
            MatchDebug.Start(nothing, null);

            foreach (var side in new[] { PlayerSide.Player1, PlayerSide.Player2 })
            {
                Assert.That(Numbers(empty.GetPlayer(side).Hand), Is.EqualTo(Numbers(normal.GetPlayer(side).Hand)));
                Assert.That(Numbers(nothing.GetPlayer(side).Hand), Is.EqualTo(Numbers(normal.GetPlayer(side).Hand)));
                Assert.That(empty.GetPlayer(side).DeckCount, Is.EqualTo(normal.GetPlayer(side).DeckCount));
                Assert.That(empty.GetPlayer(side).RemainingCost, Is.EqualTo(normal.GetPlayer(side).RemainingCost));
            }
            // 次に引くカードも同じ (シャッフルの結果が変わらない)
            Assert.That(DrawOne(empty).Number, Is.EqualTo(DrawOne(normal).Number));
        }

        [Test]
        public void Start_通常と同じく試合開始時とターン開始時を知らせて先攻の手番を始める()
        {
            var match = Make();
            MatchDebug.Start(match, new MatchOpening<TestCard>(new[] { new TestCard(900) }, null, null, null));

            Assert.That(match.IsStarted, Is.True);
            Assert.That(match.ActivePlayer, Is.EqualTo(PlayerSide.Player1));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(CostPerTurn));
            Assert.That(_rule.MatchStart, Is.EqualTo(1));
            Assert.That(_rule.TurnStart, Is.EqualTo(1));
            // 配るときは、指定したカードも山札から補う分も、ドロー時を知らせない (通常の Start と同じ)
            Assert.That(_rule.Draw, Is.EqualTo(0));
        }

        [Test]
        public void Start_指定した初期手札を先に入れて足りない分を山札から補う()
        {
            var normal = MakeStarted();
            var a = new TestCard(900);
            var b = new TestCard(901);
            var c = new TestCard(902);
            var match = Make();
            MatchDebug.Start(match, new MatchOpening<TestCard>(new[] { a }, null, new[] { b, c }, null));

            // 先攻 (1P) は通常 3 枚なので、指定の 1 枚のあとに山札の上から 2 枚 (通常の手札の先頭 2 枚と同じ)
            var hand1 = match.GetPlayer(PlayerSide.Player1).Hand;
            Assert.That(Numbers(hand1), Is.EqualTo(new[] { 900 }.Concat(Numbers(normal.GetPlayer(PlayerSide.Player1).Hand).Take(2))));
            Assert.That(hand1[0], Is.SameAs(a));
            // 後攻 (2P) は通常 4 枚なので、指定の 2 枚のあとに 2 枚
            var hand2 = match.GetPlayer(PlayerSide.Player2).Hand;
            Assert.That(Numbers(hand2), Is.EqualTo(new[] { 901, 902 }.Concat(Numbers(normal.GetPlayer(PlayerSide.Player2).Hand).Take(2))));
            // 指定したカードは山札の外から足すので、山札から抜かない
            Assert.That(match.GetPlayer(PlayerSide.Player1).DeckCount, Is.EqualTo(28));
            Assert.That(match.GetPlayer(PlayerSide.Player2).DeckCount, Is.EqualTo(28));
        }

        [Test]
        public void Start_初期手札を通常の枚数以上に指定すると山札から引かずに指定の枚数で始まる()
        {
            var match = Make();
            var five = Cards(900, 5);
            MatchDebug.Start(match, new MatchOpening<TestCard>(five, null, null, null));

            Assert.That(Numbers(match.GetPlayer(PlayerSide.Player1).Hand), Is.EqualTo(new[] { 900, 901, 902, 903, 904 }));
            Assert.That(match.GetPlayer(PlayerSide.Player1).DeckCount, Is.EqualTo(30));
            // 指定のない 2P は通常どおり 4 枚
            Assert.That(match.GetPlayer(PlayerSide.Player2).Hand.Count, Is.EqualTo(4));
        }

        [Test]
        public void Start_初期手札が手札の上限を超えると例外で試合は始まらない()
        {
            var match = Make();

            Assert.Throws<ArgumentException>(() =>
                MatchDebug.Start(match, new MatchOpening<TestCard>(null, null, Cards(900, 6), null)));
            Assert.That(match.IsStarted, Is.False);
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand, Is.Empty);
            Assert.That(match.GetPlayer(PlayerSide.Player2).Hand, Is.Empty);
            // 配っていないので、両者の山札は 30 枚のまま
            Assert.That(match.GetPlayer(PlayerSide.Player1).DeckCount, Is.EqualTo(30));
            Assert.That(match.GetPlayer(PlayerSide.Player2).DeckCount, Is.EqualTo(30));
            // シャッフルもしていないので、そのあと通常どおり始めると、同じシードの通常の試合と同じ手札になる
            var normal = MakeStarted();
            match.Start();
            Assert.That(Numbers(match.GetPlayer(PlayerSide.Player1).Hand), Is.EqualTo(Numbers(normal.GetPlayer(PlayerSide.Player1).Hand)));
            Assert.That(Numbers(match.GetPlayer(PlayerSide.Player2).Hand), Is.EqualTo(Numbers(normal.GetPlayer(PlayerSide.Player2).Hand)));
        }

        [Test]
        public void Start_初期手札を指定せずに山札の上だけ指定するとその先頭から初期手札に入る()
        {
            var normal = MakeStarted();
            var match = Make();
            MatchDebug.Start(match, new MatchOpening<TestCard>(null, Cards(950, 5), null, null));

            // 山札の上はシャッフルの直後に置くので、先攻 (1P) の最初の 3 枚は指定の先頭 3 枚
            Assert.That(Numbers(match.GetPlayer(PlayerSide.Player1).Hand), Is.EqualTo(new[] { 950, 951, 952 }));
            // 山札の上の指定は山札の外から足すので、枚数は 30 + 5 - 3
            Assert.That(match.GetPlayer(PlayerSide.Player1).DeckCount, Is.EqualTo(32));
            // 残りの指定が、手番の 1 枚目 (コスト 1) と 2 枚目 (コスト 2) で指定の順に引ける
            Assert.That(DrawOne(match).Number, Is.EqualTo(953));
            Assert.That(DrawOne(match).Number, Is.EqualTo(954));
            // 手札が上限になったので 2 枚使って空け、指定が尽きたら通常の山札の上 (通常の試合の最初の手札の 1 枚目) が続く
            var hand = match.GetPlayer(PlayerSide.Player1).Hand;
            Assert.That(match.TryUseCard(PlayerSide.Player1, hand[0]), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, hand[0]), Is.EqualTo(MatchActionResult.Success));
            Assert.That(DrawOne(match).Number, Is.EqualTo(normal.GetPlayer(PlayerSide.Player1).Hand[0].Number));
        }

        [Test]
        public void Start_先攻で初期手札を2枚指定すると山札の上の先頭1枚が手札に入り残りが山札の上に残る()
        {
            var match = Make();
            MatchDebug.Start(match, new MatchOpening<TestCard>(Cards(900, 2), Cards(950, 3), null, null));

            Assert.That(Numbers(match.GetPlayer(PlayerSide.Player1).Hand), Is.EqualTo(new[] { 900, 901, 950 }));
            Assert.That(match.GetPlayer(PlayerSide.Player1).DeckCount, Is.EqualTo(30 + 3 - 1));
            Assert.That(DrawOne(match).Number, Is.EqualTo(951));
            Assert.That(DrawOne(match).Number, Is.EqualTo(952));
        }

        [Test]
        public void Start_後攻は通常の4枚まで山札の上から補い残りを手番で引く()
        {
            var match = Make();
            MatchDebug.Start(match, new MatchOpening<TestCard>(null, null, new[] { new TestCard(900) }, Cards(960, 5)));

            Assert.That(Numbers(match.GetPlayer(PlayerSide.Player2).Hand), Is.EqualTo(new[] { 900, 960, 961, 962 }));
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.ActivePlayer, Is.EqualTo(PlayerSide.Player2));
            Assert.That(DrawOne(match).Number, Is.EqualTo(963));
        }

        [Test]
        public void Start_山札の上の並びはプレイヤーごとに指定でき指定のない人は通常どおり()
        {
            var normal = MakeStarted();
            var match = Make();
            MatchDebug.Start(match, new MatchOpening<TestCard>(null, null, null, new[] { new TestCard(960) }));

            Assert.That(Numbers(match.GetPlayer(PlayerSide.Player1).Hand), Is.EqualTo(Numbers(normal.GetPlayer(PlayerSide.Player1).Hand)));
            // 2P は指定の 1 枚が一番上なので最初の手札の 1 枚目になり、続きは通常の山札の上から
            Assert.That(Numbers(match.GetPlayer(PlayerSide.Player2).Hand),
                Is.EqualTo(new[] { 960 }.Concat(Numbers(normal.GetPlayer(PlayerSide.Player2).Hand).Take(3))));
        }

        [Test]
        public void Start_既に始めていると例外()
        {
            var match = MakeStarted();

            Assert.Throws<InvalidOperationException>(() => MatchDebug.Start(match, null));
        }

        [Test]
        public void Start_試合がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => MatchDebug.Start<TestCard>(null, null));
        }

        [Test]
        public void MatchOpening_指定のないプレイヤーは空の並びを返す()
        {
            var opening = new MatchOpening<TestCard>(new[] { new TestCard(900) }, null, null, null);

            Assert.That(opening.GetHand(PlayerSide.Player1).Count, Is.EqualTo(1));
            Assert.That(opening.GetDeckTop(PlayerSide.Player1), Is.Empty);
            Assert.That(opening.GetHand(PlayerSide.Player2), Is.Empty);
            Assert.That(opening.GetDeckTop(PlayerSide.Player2), Is.Empty);
            Assert.That(opening.IsEmpty, Is.False);
            Assert.That(new MatchOpening<TestCard>(null, null, null, null).IsEmpty, Is.True);
        }

        [Test]
        public void MatchOpening_nullのカードを含むと例外()
        {
            Assert.Throws<ArgumentException>(() => new MatchOpening<TestCard>(new TestCard[] { null }, null, null, null));
            Assert.Throws<ArgumentException>(() => new MatchOpening<TestCard>(null, null, null, new TestCard[] { null }));
        }

        [Test]
        public void MatchOpening_渡した一覧をあとで変えても影響しない()
        {
            var hand = new List<TestCard> { new TestCard(900) };
            var opening = new MatchOpening<TestCard>(hand, null, null, null);
            hand.Add(new TestCard(901));

            Assert.That(opening.GetHand(PlayerSide.Player1).Count, Is.EqualTo(1));
        }

        // ---- 手札にカードを足す ----

        [Test]
        public void TryAddCardToHand_手札の最後に足し山札と捨て札とコストは変わらない()
        {
            var match = MakeStarted();
            var player = match.GetPlayer(PlayerSide.Player1);
            var card = new TestCard(900);
            var deck = player.DeckCount;
            var discard = player.DiscardCount;
            var cost = player.RemainingCost;

            Assert.That(MatchDebug.TryAddCardToHand(match, PlayerSide.Player1, card), Is.True);
            Assert.That(player.Hand.Count, Is.EqualTo(4));
            Assert.That(player.Hand[3], Is.SameAs(card));
            Assert.That(player.DeckCount, Is.EqualTo(deck));
            Assert.That(player.DiscardCount, Is.EqualTo(discard));
            Assert.That(player.RemainingCost, Is.EqualTo(cost));
        }

        [Test]
        public void TryAddCardToHand_ドロー時を知らせずドローの回数にも数えない()
        {
            var match = MakeStarted();
            var player = match.GetPlayer(PlayerSide.Player1);

            MatchDebug.TryAddCardToHand(match, PlayerSide.Player1, new TestCard(900));

            Assert.That(_rule.Draw, Is.EqualTo(0));
            // 手番の 1 枚目のドローのコストのまま
            Assert.That(player.NextDrawCost, Is.EqualTo(1));
        }

        [Test]
        public void TryAddCardToHand_手番でない人の手札にも足せる()
        {
            var match = MakeStarted();
            var card = new TestCard(900);

            Assert.That(MatchDebug.TryAddCardToHand(match, PlayerSide.Player2, card), Is.True);
            Assert.That(match.GetPlayer(PlayerSide.Player2).Hand.Last(), Is.SameAs(card));
        }

        [Test]
        public void TryAddCardToHand_手札が上限なら足さずにfalse()
        {
            var match = MakeStarted();
            var player = match.GetPlayer(PlayerSide.Player2);
            // 後攻は 4 枚で始まるので、1 枚足すと上限の 5 枚
            Assert.That(MatchDebug.TryAddCardToHand(match, PlayerSide.Player2, new TestCard(900)), Is.True);

            Assert.That(MatchDebug.TryAddCardToHand(match, PlayerSide.Player2, new TestCard(901)), Is.False);
            Assert.That(player.Hand.Count, Is.EqualTo(5));
        }

        [Test]
        public void TryAddCardToHand_足したカードを使える()
        {
            var match = MakeStarted();
            var card = new TestCard(900);
            MatchDebug.TryAddCardToHand(match, PlayerSide.Player1, card);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player1).DiscardCount, Is.EqualTo(1));
        }

        [Test]
        public void TryAddCardToHand_試合が終わったあとはfalse()
        {
            var match = MakeStarted();
            MatchDebug.TrySetHealth(match, PlayerSide.Player2, 0);

            Assert.That(MatchDebug.TryAddCardToHand(match, PlayerSide.Player1, new TestCard(900)), Is.False);
            Assert.That(match.GetPlayer(PlayerSide.Player1).Hand.Count, Is.EqualTo(3));
        }

        [Test]
        public void TryAddCardToHand_始める前とnullと定義されていないプレイヤーは例外()
        {
            var notStarted = Make();
            var match = MakeStarted();

            Assert.Throws<InvalidOperationException>(() => MatchDebug.TryAddCardToHand(notStarted, PlayerSide.Player1, new TestCard(900)));
            Assert.Throws<ArgumentNullException>(() => MatchDebug.TryAddCardToHand(match, PlayerSide.Player1, null));
            Assert.Throws<ArgumentNullException>(() => MatchDebug.TryAddCardToHand<TestCard>(null, PlayerSide.Player1, new TestCard(900)));
            Assert.Throws<ArgumentOutOfRangeException>(() => MatchDebug.TryAddCardToHand(match, (PlayerSide)99, new TestCard(900)));
        }

        // ---- 残りのコスト ----

        [Test]
        public void TrySetRemainingCost_残りのコストを1ターンの量より多くも0にも書き換えられる()
        {
            var match = MakeStarted();
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(MatchDebug.TrySetRemainingCost(match, PlayerSide.Player1, 99), Is.True);
            Assert.That(player.RemainingCost, Is.EqualTo(99));
            Assert.That(MatchDebug.TrySetRemainingCost(match, PlayerSide.Player1, 0), Is.True);
            Assert.That(player.RemainingCost, Is.EqualTo(0));
            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.NotEnoughCost));
        }

        [Test]
        public void TrySetRemainingCost_払った合計には数えない()
        {
            var match = MakeStarted();
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryDraw(PlayerSide.Player1);

            MatchDebug.TrySetRemainingCost(match, PlayerSide.Player1, 2);

            Assert.That(player.CostPaidThisTurn, Is.EqualTo(1));
        }

        [Test]
        public void TrySetRemainingCost_手番でない人も書き換えられ次の自分の手番の補充で置き換わる()
        {
            var match = MakeStarted();
            var player2 = match.GetPlayer(PlayerSide.Player2);

            Assert.That(MatchDebug.TrySetRemainingCost(match, PlayerSide.Player2, 7), Is.True);
            Assert.That(player2.RemainingCost, Is.EqualTo(7));
            match.EndTurn(PlayerSide.Player1);
            Assert.That(player2.RemainingCost, Is.EqualTo(CostPerTurn));
        }

        [Test]
        public void TrySetRemainingCost_書き換えた残りも手番の終わりのナイトの持ち越しの元になる()
        {
            var match = Make(PieceKind.Knight);
            match.Start();
            var player1 = match.GetPlayer(PlayerSide.Player1);

            // 書き換えなければ残り 10 のうち 1 を持ち越して次は 11 になるが、0 に書き換えると持ち越しも 0 になる
            MatchDebug.TrySetRemainingCost(match, PlayerSide.Player1, 0);
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);
            Assert.That(player1.RemainingCost, Is.EqualTo(CostPerTurn));

            // 1 ターンの量より多く書き換えても、持ち越すのはナイトの上限 (1) まで
            MatchDebug.TrySetRemainingCost(match, PlayerSide.Player1, 50);
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);
            Assert.That(player1.RemainingCost, Is.EqualTo(CostPerTurn + 1));
        }

        [Test]
        public void TrySetRemainingCost_負なら例外で変えない()
        {
            var match = MakeStarted();

            Assert.Throws<ArgumentOutOfRangeException>(() => MatchDebug.TrySetRemainingCost(match, PlayerSide.Player1, -1));
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(CostPerTurn));
        }

        [Test]
        public void TrySetRemainingCost_試合が終わったあとはfalseで始める前は例外()
        {
            var match = MakeStarted();
            MatchDebug.TrySetHealth(match, PlayerSide.Player1, 0);

            Assert.That(MatchDebug.TrySetRemainingCost(match, PlayerSide.Player1, 5), Is.False);
            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(CostPerTurn));
            Assert.Throws<InvalidOperationException>(() => MatchDebug.TrySetRemainingCost(Make(), PlayerSide.Player1, 5));
        }

        // ---- 駒の体力 ----

        [Test]
        public void TrySetHealth_体力を書き換えダメージ時と回復時を知らせない()
        {
            var match = MakeStarted();
            var health = match.GetPlayer(PlayerSide.Player2).Piece.Health;

            Assert.That(MatchDebug.TrySetHealth(match, PlayerSide.Player2, 7), Is.True);
            Assert.That(health.Current, Is.EqualTo(7));
            Assert.That(MatchDebug.TrySetHealth(match, PlayerSide.Player2, 18), Is.True);
            Assert.That(health.Current, Is.EqualTo(18));
            Assert.That(_rule.TakeDamage, Is.EqualTo(0));
            Assert.That(_rule.Healed, Is.EqualTo(0));
        }

        [Test]
        public void TrySetHealth_最低値は下げたときだけ下がり上げても戻らない()
        {
            var match = MakeStarted();
            var health = match.GetPlayer(PlayerSide.Player1).Piece.Health;

            MatchDebug.TrySetHealth(match, PlayerSide.Player1, 5);
            MatchDebug.TrySetHealth(match, PlayerSide.Player1, 15);

            Assert.That(health.Current, Is.EqualTo(15));
            Assert.That(health.Lowest, Is.EqualTo(5));
        }

        [Test]
        public void TrySetHealth_上限まで書き換えられ上限を超えるか負なら例外で変えない()
        {
            var match = MakeStarted();
            var health = match.GetPlayer(PlayerSide.Player1).Piece.Health;
            MatchDebug.TrySetHealth(match, PlayerSide.Player1, 10);

            Assert.That(MatchDebug.TrySetHealth(match, PlayerSide.Player1, 20), Is.True);
            Assert.That(health.Current, Is.EqualTo(20));
            Assert.Throws<ArgumentOutOfRangeException>(() => MatchDebug.TrySetHealth(match, PlayerSide.Player1, 21));
            Assert.Throws<ArgumentOutOfRangeException>(() => MatchDebug.TrySetHealth(match, PlayerSide.Player1, -1));
            Assert.That(health.Current, Is.EqualTo(20));
        }

        [Test]
        public void TrySetHealth_0にすると戦闘不能で試合が終わり試合終了時を1回だけ知らせる()
        {
            var match = MakeStarted();

            Assert.That(MatchDebug.TrySetHealth(match, PlayerSide.Player2, 0), Is.True);

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.IsDefeated, Is.True);
            Assert.That(match.IsOver, Is.True);
            Assert.That(match.Result.Outcome, Is.EqualTo(MatchOutcome.Player1Won));
            Assert.That(_rule.MatchEnd, Is.EqualTo(1));
            // 終わったあとは書き換えられない (戦闘不能から戻さない)
            Assert.That(MatchDebug.TrySetHealth(match, PlayerSide.Player2, 10), Is.False);
            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(0));
            Assert.That(_rule.MatchEnd, Is.EqualTo(1));
        }

        [Test]
        public void TrySetHealth_始める前は例外()
        {
            Assert.Throws<InvalidOperationException>(() => MatchDebug.TrySetHealth(Make(), PlayerSide.Player1, 5));
        }
    }
}
