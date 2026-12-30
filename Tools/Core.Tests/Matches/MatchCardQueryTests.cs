using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Tests.Cards;
using Chess.Core.Timings;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Matches
{
    /// <summary>
    /// 画面がカードを使う前に問い合わせる口 (<see cref="Match{TCard}.CheckUseCard"/>、<see cref="Match{TCard}.CreateCardQueryContext"/>) のテスト (#26、docs/decisions/0024 の「画面が問い合わせ用の場面を作る口」)
    /// どちらも状態を変えない
    /// </summary>
    public class MatchCardQueryTests
    {
        /// <summary>8×8 の標準の設定</summary>
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>1P の駒</summary>
        private Piece _piece1;

        /// <summary>2P の駒</summary>
        private Piece _piece2;

        /// <summary>カード使用時にコストを書き換えるか断る処理</summary>
        private sealed class CardUseRule : TimingRule
        {
            /// <summary>書き換えたコスト なければ null</summary>
            public int? Cost;

            /// <summary>断るか</summary>
            public bool Refuse;

            /// <summary>カード使用時にコストを書き換えるか断る</summary>
            public override void OnCardUse(CardUseArgs args)
            {
                if (Cost.HasValue) args.Cost = Cost.Value;
                if (Refuse) args.Cancel();
            }
        }

        /// <summary>
        /// 1P (キング) を (3, 3)、2P (キング) を (3, 6) に置き、1P が先攻の試合を始める
        /// 山札はシャッフルせず末尾から配るので、1P の手札に cards が入る
        /// </summary>
        /// <param name="cost">毎手番のコスト</param>
        /// <param name="cards">1P の手札に入れるカード (2 枚まで)</param>
        /// <param name="rules">足すタイミングの処理</param>
        private Match<Card> MakeStarted(int cost, Card[] cards, params TimingRule[] rules)
        {
            var board = new GameBoard(Config);
            _piece1 = new Piece(PieceKind.King, PlayerSide.Player1, Config);
            _piece2 = new Piece(PieceKind.King, PlayerSide.Player2, Config);
            board.Place(_piece1, new BoardPosition(3, 3));
            board.Place(_piece2, new BoardPosition(3, 6));
            var match = new Match<Card>(Config, board, _piece1, _piece2,
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10).Concat(cards), new CardEffectTests.NoShuffleRandom()),
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10), new CardEffectTests.NoShuffleRandom()),
                new FixedCostSupply(cost), PlayerSide.Player1, rules);
            match.Start();
            return match;
        }

        /// <summary>村の井戸 (回復 2、コスト 1)</summary>
        private static Card Well => CardCatalog.Get(CardCatalog.CommonVillageWell);

        [Test]
        public void 確かめる_使えるカードは成功を返し手札とコストは変わらない()
        {
            var match = MakeStarted(3, new[] { Well });
            var player = match.GetPlayer(PlayerSide.Player1);
            Assert.That(match.CheckUseCard(PlayerSide.Player1, Well), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.HandCount, Is.EqualTo(3));
            Assert.That(player.RemainingCost, Is.EqualTo(3));
        }

        [Test]
        public void 確かめる_コストが足りなければコスト不足()
        {
            var match = MakeStarted(0, new[] { Well });
            Assert.That(match.CheckUseCard(PlayerSide.Player1, Well), Is.EqualTo(MatchActionResult.NotEnoughCost));
        }

        [Test]
        public void 確かめる_カード使用時の処理が変えたコストで比べる()
        {
            var match = MakeStarted(3, new[] { Well }, new CardUseRule { Cost = 4 });
            Assert.That(match.CheckUseCard(PlayerSide.Player1, Well), Is.EqualTo(MatchActionResult.NotEnoughCost));
        }

        [Test]
        public void 確かめる_カード使用時の処理が断れば使えない()
        {
            var match = MakeStarted(3, new[] { Well }, new CardUseRule { Refuse = true });
            Assert.That(match.CheckUseCard(PlayerSide.Player1, Well), Is.EqualTo(MatchActionResult.CannotApply));
        }

        [Test]
        public void 確かめる_効果を与えられないカードは使えない()
        {
            // 狼煙台は 1 回の手番に 1 枚だけ 1 枚目を使ったあとの 2 枚目は使えない
            Card beacon = CardCatalog.Get(CardCatalog.RookBeacon);
            var match = MakeStarted(3, new[] { beacon, beacon });
            Assert.That(match.TryUseCard(PlayerSide.Player1, beacon), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.CheckUseCard(PlayerSide.Player1, beacon), Is.EqualTo(MatchActionResult.CannotApply));
        }

        [Test]
        public void 確かめる_手札にないカードは手札にない()
        {
            var match = MakeStarted(3, new[] { Well });
            Assert.That(match.CheckUseCard(PlayerSide.Player1, CardCatalog.Get(CardCatalog.CommonLogs)), Is.EqualTo(MatchActionResult.NotInHand));
        }

        [Test]
        public void 確かめる_手番でない人は手番でない()
        {
            var match = MakeStarted(3, new[] { Well });
            Assert.That(match.CheckUseCard(PlayerSide.Player2, Well), Is.EqualTo(MatchActionResult.NotYourTurn));
        }

        [Test]
        public void 確かめる_確かめた結果は使ったときの結果と同じ()
        {
            var match = MakeStarted(3, new[] { Well });
            MatchActionResult checkedResult = match.CheckUseCard(PlayerSide.Player1, Well);
            Assert.That(match.TryUseCard(PlayerSide.Player1, Well), Is.EqualTo(checkedResult));
        }

        [Test]
        public void 確かめる_試合が終わったら試合が終わった()
        {
            var match = MakeStarted(3, new[] { Well });
            _piece2.Health.Damage(_piece2.Health.Max);
            Assert.That(match.CheckUseCard(PlayerSide.Player1, Well), Is.EqualTo(MatchActionResult.MatchOver));
        }

        [Test]
        public void 確かめる_続きの移動を選ぶ途中はほかのカードを使えない()
        {
            // 千鳥足の行軍を使うと 1 回目だけ動き、2 回目を選ぶ途中になる (docs/decisions/0028)
            Card zigzag = CardCatalog.Get(CardCatalog.PawnZigzagMarch);
            var match = MakeStarted(10, new[] { Well, zigzag });
            Assert.That(match.TryUseCard(PlayerSide.Player1, zigzag, new BoardPosition(2, 4)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.HasFollowUpMove, Is.True);
            Assert.That(match.CheckUseCard(PlayerSide.Player1, Well), Is.EqualTo(MatchActionResult.FollowUpMovePending));
        }

        [Test]
        public void 確かめる_行き先を選ぶカードは候補があれば使える()
        {
            // 渡し舟は上下左右の 2 マス先 (3, 3) からは (3, 5) などが空いている
            Card ferry = CardCatalog.Get(CardCatalog.CommonFerry);
            var match = MakeStarted(3, new[] { ferry });
            Assert.That(match.CheckUseCard(PlayerSide.Player1, ferry), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 確かめる_始める前は例外()
        {
            var board = new GameBoard(Config);
            var piece1 = new Piece(PieceKind.King, PlayerSide.Player1, Config);
            var piece2 = new Piece(PieceKind.King, PlayerSide.Player2, Config);
            board.Place(piece1, new BoardPosition(3, 3));
            board.Place(piece2, new BoardPosition(3, 6));
            var match = new Match<Card>(Config, board, piece1, piece2,
                new DeckPile<Card>(new[] { Well }, new CardEffectTests.NoShuffleRandom()),
                new DeckPile<Card>(new[] { Well }, new CardEffectTests.NoShuffleRandom()),
                new FixedCostSupply(3), PlayerSide.Player1);
            Assert.Throws<InvalidOperationException>(() => match.CheckUseCard(PlayerSide.Player1, Well));
        }

        [Test]
        public void 確かめる_カードがnullなら例外()
        {
            var match = MakeStarted(3, new[] { Well });
            Assert.Throws<ArgumentNullException>(() => match.CheckUseCard(PlayerSide.Player1, null));
        }

        [Test]
        public void 場面_手番の人の駒から攻撃の範囲を求められる()
        {
            var logs = (AttackCard)CardCatalog.Get(CardCatalog.CommonLogs);
            var match = MakeStarted(3, new Card[] { logs });
            var results = new List<BoardPosition>();
            logs.Range.GetPositions(match.CreateCardQueryContext(logs), results);
            // 転がる丸太は自分の駒 (3, 3) の前方 2 マス目の横一列 1P の前方は行が増える向き
            Assert.That(results, Is.EquivalentTo(Enumerable.Range(0, 8).Select(x => new BoardPosition(x, 5))));
        }

        [Test]
        public void 場面_満タンなら回復カードは効果がないとわかる()
        {
            var well = (HealCard)Well;
            var match = MakeStarted(3, new Card[] { well });
            Assert.That(well.HasNoEffect(match.CreateCardQueryContext(well)), Is.True);
            _piece1.Health.Damage(1);
            Assert.That(well.HasNoEffect(match.CreateCardQueryContext(well)), Is.False);
        }

        [Test]
        public void 場面_使う人は手番の人()
        {
            var match = MakeStarted(3, new[] { Well });
            match.EndTurn(PlayerSide.Player1);
            CardContext context = match.CreateCardQueryContext(Well);
            Assert.That(context.User, Is.SameAs(_piece2));
            Assert.That(context.Player.Side, Is.EqualTo(PlayerSide.Player2));
        }

        [Test]
        public void 場面_カードがnullなら例外()
        {
            var match = MakeStarted(3, new[] { Well });
            Assert.Throws<ArgumentNullException>(() => match.CreateCardQueryContext(null));
        }
    }
}
