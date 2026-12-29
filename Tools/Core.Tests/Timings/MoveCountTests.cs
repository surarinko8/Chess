using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Tests.Cards;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Timings
{
    /// <summary>
    /// この手番に自分の駒が移動した回数の欄 (CardPlayer.MovesThisTurn) のテスト (風車への突撃のため、#108、docs/decisions/0026)
    /// 移動終了時の既定の処理が数え、ターン開始時の既定の処理が戻す
    /// </summary>
    public class MoveCountTests
    {
        /// <summary>8×8 の標準の設定</summary>
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>1P (キング) を (3, 1)、2P (キング) を (3, 6) に置き、1P が先攻の試合を始める 1P の手札の末尾に cards が入る</summary>
        private static Match<Card> MakeStarted(params Card[] cards)
        {
            var board = new GameBoard(Config);
            var piece1 = new Piece(PieceKind.King, PlayerSide.Player1, Config);
            var piece2 = new Piece(PieceKind.King, PlayerSide.Player2, Config);
            board.Place(piece1, new BoardPosition(3, 1));
            board.Place(piece2, new BoardPosition(3, 6));
            var match = new Match<Card>(Config, board, piece1, piece2,
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10).Concat(cards), new CardEffectTests.NoShuffleRandom()),
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10), new CardEffectTests.NoShuffleRandom()),
                new FixedCostSupply(10), PlayerSide.Player1);
            match.Start();
            return match;
        }

        [Test]
        public void 試合の始めは0()
        {
            var match = MakeStarted();

            Assert.That(match.GetPlayer(PlayerSide.Player1).MovesThisTurn, Is.EqualTo(0));
            Assert.That(match.GetPlayer(PlayerSide.Player2).MovesThisTurn, Is.EqualTo(0));
        }

        [Test]
        public void 通常の移動のたびに動いた駒の持ち主の回数が増える()
        {
            var match = MakeStarted();

            match.TryMove(PlayerSide.Player1, Direction.Up);
            match.TryMove(PlayerSide.Player1, Direction.Right);

            Assert.That(match.GetPlayer(PlayerSide.Player1).MovesThisTurn, Is.EqualTo(2));
            Assert.That(match.GetPlayer(PlayerSide.Player2).MovesThisTurn, Is.EqualTo(0));
        }

        [Test]
        public void カードによる移動も数える()
        {
            // 「この手番に移動していれば」は通常の移動もカードによる移動も数える (ユーザーの判断、docs/decisions/0026)
            var ruts = CardCatalog.Get(CardCatalog.RookIronRuts);
            var match = MakeStarted(ruts);

            Assert.That(match.TryUseCard(PlayerSide.Player1, ruts, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.Success));
            match.TryMove(PlayerSide.Player1, Direction.Up);

            Assert.That(match.GetPlayer(PlayerSide.Player1).MovesThisTurn, Is.EqualTo(2));
        }

        [Test]
        public void 動けなかった移動は数えない()
        {
            var match = MakeStarted();

            // キングは 2 マス先へは動けない
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.CannotMove));

            Assert.That(match.GetPlayer(PlayerSide.Player1).MovesThisTurn, Is.EqualTo(0));
        }

        [Test]
        public void 自分の次の手番が始まると0に戻る()
        {
            var match = MakeStarted();
            var player1 = match.GetPlayer(PlayerSide.Player1);
            match.TryMove(PlayerSide.Player1, Direction.Up);
            match.EndTurn(PlayerSide.Player1);
            match.TryMove(PlayerSide.Player2, Direction.Down);

            // 相手の手番のあいだは自分の回数は前の手番のまま (読むのは自分の手番だけ)
            Assert.That(player1.MovesThisTurn, Is.EqualTo(1));
            Assert.That(match.GetPlayer(PlayerSide.Player2).MovesThisTurn, Is.EqualTo(1));

            match.EndTurn(PlayerSide.Player2);

            Assert.That(player1.MovesThisTurn, Is.EqualTo(0));
        }
    }
}
