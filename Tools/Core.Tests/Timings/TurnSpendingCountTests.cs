using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using NUnit.Framework;
using static Chess.Core.Tests.Cards.LastingEffectMatches;

namespace Chess.Core.Tests.Timings
{
    /// <summary>
    /// 手番の中の通常の移動とコストの使い方を数える欄のテスト (鎖の一閃・浪費の報い・足音の代償のため、#120、docs/decisions/0032)
    /// 欄はその人の手番の値で、自分のターン開始時に 0 に戻す 自分の手番に相手の欄を読むと、直前の相手の手番の値になる
    /// コストは実際に払った量で数える (ユーザーの判断、#120)
    /// </summary>
    public class TurnSpendingCountTests
    {
        /// <summary>鉄の轍 (コスト 1、上下左右へ 3 マスまで進む)</summary>
        private static Card IronRuts => CardCatalog.Get(CardCatalog.RookIronRuts);

        /// <summary>騎士の挑戦状 (コスト 1、1 枚引く)</summary>
        private static Card Gauntlet => CardCatalog.Get(CardCatalog.KnightGauntlet);

        /// <summary>鉛の足枷 (コスト 2、相手の次の手番の通常の移動が 1 マスにつき 2)</summary>
        private static Card LeadShackle => CardCatalog.Get(CardCatalog.QueenLeadShackle);

        /// <summary>霧の帳 (コスト 2、相手の次の手番のドローのコストが 1 枚ごとに +1)</summary>
        private static Card FogVeil => CardCatalog.Get(CardCatalog.QueenFogVeil);

        /// <summary>1P (キング) を (3, 1)、2P (キング) を (3, 6) に置き、1P が先攻の試合を始める</summary>
        private static Match<Card> MakeStarted(Card[] deck1, Card[] deck2)
        {
            return Start(PieceKind.King, (3, 1), PieceKind.King, (3, 6), deck1, deck2);
        }

        [Test]
        public void 試合の始めはどれも0()
        {
            var match = MakeStarted(new Card[0], new Card[0]);

            foreach (var side in new[] { PlayerSide.Player1, PlayerSide.Player2 })
            {
                var player = match.GetPlayer(side);
                Assert.That(player.NormalMovesThisTurn, Is.EqualTo(0));
                Assert.That(player.MoveCostThisTurn, Is.EqualTo(0));
                Assert.That(player.CardAndDrawCostThisTurn, Is.EqualTo(0));
                Assert.That(player.CostPaidThisTurn, Is.EqualTo(0));
            }
        }

        [Test]
        public void 通常の移動の回数と払ったコストを数える()
        {
            var match = MakeStarted(new Card[0], new Card[0]);

            match.TryMove(PlayerSide.Player1, Direction.Up);
            match.TryMove(PlayerSide.Player1, Direction.Right);

            var player = match.GetPlayer(PlayerSide.Player1);
            Assert.That(player.NormalMovesThisTurn, Is.EqualTo(2));
            Assert.That(player.MoveCostThisTurn, Is.EqualTo(2));
            Assert.That(player.CardAndDrawCostThisTurn, Is.EqualTo(0));
            Assert.That(match.GetPlayer(PlayerSide.Player2).NormalMovesThisTurn, Is.EqualTo(0));
        }

        [Test]
        public void 移動のコストは鉛の足枷で変わったあとの値で数える()
        {
            var match = MakeStarted(new[] { LeadShackle }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, LeadShackle);
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.TryMove(PlayerSide.Player2, Direction.Down), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).MoveCostThisTurn, Is.EqualTo(2));
        }

        [Test]
        public void カードによる移動は通常の移動に数えず_移動補助カードのコストはカードの側に入る()
        {
            var match = MakeStarted(new[] { IronRuts }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, IronRuts, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.Success));

            var player = match.GetPlayer(PlayerSide.Player1);
            Assert.That(player.NormalMovesThisTurn, Is.EqualTo(0));
            Assert.That(player.MoveCostThisTurn, Is.EqualTo(0));
            Assert.That(player.CardAndDrawCostThisTurn, Is.EqualTo(1));
        }

        [Test]
        public void ドローとカードに払ったコストを合わせて数える()
        {
            var match = MakeStarted(new[] { Gauntlet }, new Card[0]);

            // 1 枚目のドローは 1、2 枚目は 2、騎士の挑戦状は 1 (効果で引く 1 枚はコストを払わないので 0)
            match.TryDraw(PlayerSide.Player1);
            match.TryDraw(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player1, Gauntlet), Is.EqualTo(MatchActionResult.Success));
            match.TryMove(PlayerSide.Player1, Direction.Up);

            var player = match.GetPlayer(PlayerSide.Player1);
            Assert.That(player.CardAndDrawCostThisTurn, Is.EqualTo(4));
            Assert.That(player.MoveCostThisTurn, Is.EqualTo(1));
            Assert.That(player.CostPaidThisTurn, Is.EqualTo(5));
        }

        [Test]
        public void ドローのコストは霧の帳で変わったあとの値で数える()
        {
            var match = MakeStarted(new[] { FogVeil }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, FogVeil);
            match.EndTurn(PlayerSide.Player1);
            // 2P は手札が 4 枚なので 1 枚引ける
            Assert.That(match.TryDraw(PlayerSide.Player2), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).CardAndDrawCostThisTurn, Is.EqualTo(2));
        }

        [Test]
        public void 失敗した操作は数えない()
        {
            var match = MakeStarted(new Card[0], new Card[0]);

            // キングは 2 マス先へは動けない 2P の手札は 4 枚で、2 枚目のドローは手札の上限で引けない
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.CannotMove));
            match.EndTurn(PlayerSide.Player1);
            match.TryDraw(PlayerSide.Player2);
            Assert.That(match.TryDraw(PlayerSide.Player2), Is.EqualTo(MatchActionResult.HandFull));

            Assert.That(match.GetPlayer(PlayerSide.Player1).NormalMovesThisTurn, Is.EqualTo(0));
            Assert.That(match.GetPlayer(PlayerSide.Player2).CardAndDrawCostThisTurn, Is.EqualTo(1));
        }

        [Test]
        public void 狼煙台で増えたコストは払った量に入らない()
        {
            // 狼煙台はコスト 0 で、この手番に使えるコスト +2 (自分に 2 ダメージ) 増えた分は「使える量」なので数えない
            var beacon = CardCatalog.Get(CardCatalog.RookBeacon);
            var match = MakeStarted(new[] { beacon }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, beacon), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost + 2));
            Assert.That(player.CostPaidThisTurn, Is.EqualTo(0));
            Assert.That(player.CardAndDrawCostThisTurn, Is.EqualTo(0));

            match.TryDraw(PlayerSide.Player1);

            Assert.That(player.CardAndDrawCostThisTurn, Is.EqualTo(1));
        }

        [Test]
        public void 宝物庫の扉で増えた次の手番の補充のあとも払った量は0から数える()
        {
            var treasury = CardCatalog.Get(CardCatalog.KingTreasury);
            var match = MakeStarted(new[] { treasury }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, treasury);
            Assert.That(player.CostPaidThisTurn, Is.EqualTo(1));

            SkipRound(match);

            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost + 2));
            Assert.That(player.CostPaidThisTurn, Is.EqualTo(0));
            Assert.That(player.CardAndDrawCostThisTurn, Is.EqualTo(0));
        }

        [Test]
        public void コストが足りずに使えなかったカードは数えない()
        {
            // 足音の代償 (コスト 4) を 3 枚持ち、2 枚使うと残りは 2 で 3 枚目は使えない
            var toll = CardCatalog.Get(CardCatalog.QueenTollOfSteps);
            var match = MakeStarted(new[] { toll, toll, toll }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, toll), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, toll), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, toll), Is.EqualTo(MatchActionResult.NotEnoughCost));

            Assert.That(match.GetPlayer(PlayerSide.Player1).CardAndDrawCostThisTurn, Is.EqualTo(8));
        }

        [Test]
        public void 相手の手番のあいだは残り_自分の次の手番が始まると0に戻る()
        {
            var match = MakeStarted(new Card[0], new Card[0]);
            var player1 = match.GetPlayer(PlayerSide.Player1);
            match.TryMove(PlayerSide.Player1, Direction.Up);
            match.TryDraw(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player1);
            match.TryMove(PlayerSide.Player2, Direction.Down);

            // 2P の手番から見た 1P の欄は、直前の 1P の手番の値
            Assert.That(player1.NormalMovesThisTurn, Is.EqualTo(1));
            Assert.That(player1.MoveCostThisTurn, Is.EqualTo(1));
            Assert.That(player1.CardAndDrawCostThisTurn, Is.EqualTo(1));

            match.EndTurn(PlayerSide.Player2);

            Assert.That(player1.NormalMovesThisTurn, Is.EqualTo(0));
            Assert.That(player1.MoveCostThisTurn, Is.EqualTo(0));
            Assert.That(player1.CardAndDrawCostThisTurn, Is.EqualTo(0));
            Assert.That(match.GetPlayer(PlayerSide.Player2).NormalMovesThisTurn, Is.EqualTo(1));
        }
    }
}
