using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    /// <summary>攻撃カード (AttackCard) と攻撃範囲 (RelativeRange / AbsoluteRange) のテスト。</summary>
    public class AttackCardTests
    {
        private static readonly GameConfig Config = GameConfig.Standard;

        private static Piece Place(GameBoard board, PlayerSide owner, int x, int y)
        {
            var piece = new Piece(PieceKind.Pawn, owner, Config);
            board.Place(piece, new BoardPosition(x, y));
            return piece;
        }

        private static List<BoardPosition> Positions(AttackRange range, CardContext context)
        {
            var results = new List<BoardPosition> { new BoardPosition(99, 99) };
            range.GetPositions(context, results);
            return results;
        }

        private static AttackCard Attack(AttackRange range, int damage = 3, bool friendly = false, int cost = 1)
            => new AttackCard("仮の攻撃", cost, DeckType.Common, range, damage, friendly);

        /// <summary>カードを手札に 1 枚持ち、十分なコストで使う (Apply は Core の外から呼べないので TryUse 経由)。</summary>
        private static void Use(AttackCard card, CardContext context)
        {
            var result = CardActions.TryUse(HandWith(card, 10, out _), card, context);
            Assert.That(result, Is.EqualTo(PlayResult.Success));
        }

        private static PlayerCards<Card> HandWith(Card card, int cost, out TurnCost turnCost)
        {
            var pile = new DeckPile<Card>(new[] { card }, new Random(1));
            turnCost = new TurnCost(new FixedCostSupply(cost));
            turnCost.StartTurn(1);
            var cards = new PlayerCards<Card>(pile, turnCost, Config);
            cards.StartTurn();
            cards.DrawFree(1);
            return cards;
        }

        [Test]
        public void 相対範囲_Player1の前方は上_右は盤のX増加()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 3, 2);
            var range = new RelativeRange(new[] { new RangeOffset(2, 0), new RangeOffset(1, 1) });

            Assert.That(Positions(range, new CardContext(user, board)),
                Is.EqualTo(new[] { new BoardPosition(3, 4), new BoardPosition(4, 3) }));
        }

        [Test]
        public void 相対範囲_Player2の前方は下_右は盤のX減少()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player2, 3, 5);
            var range = new RelativeRange(new[] { new RangeOffset(2, 0), new RangeOffset(1, 1) });

            Assert.That(Positions(range, new CardContext(user, board)),
                Is.EqualTo(new[] { new BoardPosition(3, 3), new BoardPosition(2, 4) }));
        }

        [Test]
        public void 相対範囲_盤外のマスは除く()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 0, Config.BoardHeight - 1);
            var range = new RelativeRange(new[] { new RangeOffset(1, 0), new RangeOffset(0, -1), new RangeOffset(0, 1), new RangeOffset(-1, 0) });

            Assert.That(Positions(range, new CardContext(user, board)),
                Is.EqualTo(new[] { new BoardPosition(1, Config.BoardHeight - 1), new BoardPosition(0, Config.BoardHeight - 2) }));
        }

        [Test]
        public void 絶対範囲_駒の持ち主に関わらず同じマスで盤外は除く()
        {
            var board = new GameBoard(Config);
            var p1 = Place(board, PlayerSide.Player1, 0, 0);
            var p2 = Place(board, PlayerSide.Player2, 7, 7);
            var range = new AbsoluteRange(new[] { new BoardPosition(4, 3), new BoardPosition(-1, 0), new BoardPosition(4, 4), new BoardPosition(4, Config.BoardHeight) });
            var expected = new[] { new BoardPosition(4, 3), new BoardPosition(4, 4) };

            Assert.That(Positions(range, new CardContext(p1, board)), Is.EqualTo(expected));
            Assert.That(Positions(range, new CardContext(p2, board)), Is.EqualTo(expected));
        }

        [Test]
        public void 攻撃カードは種類が攻撃で値を持つ()
        {
            var range = new AbsoluteRange(new BoardPosition[0]);
            var card = new AttackCard("攻", 2, DeckType.Rook, range, 4, true);

            Assert.That(card.Kind, Is.EqualTo(CardKind.Attack));
            Assert.That(card.Range, Is.SameAs(range));
            Assert.That(card.Damage, Is.InstanceOf<FixedDamage>());
            Assert.That(((FixedDamage)card.Damage).Amount, Is.EqualTo(4));
            Assert.That(card.FriendlyFire, Is.True);
        }

        [Test]
        public void ダメージが1未満や範囲がnullなら例外()
        {
            var range = new AbsoluteRange(new BoardPosition[0]);
            Assert.Throws<ArgumentOutOfRangeException>(() => new AttackCard("攻", 1, DeckType.Common, range, 0, false));
            Assert.Throws<ArgumentNullException>(() => new AttackCard("攻", 1, DeckType.Common, null, 1, false));
        }

        [Test]
        public void 範囲の敵にダメージを与え_範囲外の敵は無傷()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 3, 2);
            var inRange = Place(board, PlayerSide.Player2, 3, 4);
            var outside = Place(board, PlayerSide.Player2, 5, 5);
            var card = Attack(new RelativeRange(new[] { new RangeOffset(2, 0) }), 3);
            var cards = HandWith(card, 5, out var turnCost);

            var result = CardActions.TryUse(cards, card, new CardContext(user, board));

            Assert.That(result, Is.EqualTo(PlayResult.Success));
            Assert.That(inRange.Health.Current, Is.EqualTo(Config.MaxHealth - 3));
            Assert.That(outside.Health.Current, Is.EqualTo(Config.MaxHealth));
        }

        [Test]
        public void 範囲に敵が複数いれば全員に同じダメージ()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 0, 0);
            var a = Place(board, PlayerSide.Player2, 1, 1);
            var b = Place(board, PlayerSide.Player2, 2, 2);
            var card = Attack(new AbsoluteRange(new[] { new BoardPosition(1, 1), new BoardPosition(2, 2) }), 2);

            Use(card, new CardContext(user, board));

            Assert.That(a.Health.Current, Is.EqualTo(Config.MaxHealth - 2));
            Assert.That(b.Health.Current, Is.EqualTo(Config.MaxHealth - 2));
        }

        [Test]
        public void 味方への攻撃なしなら使った駒を含む味方は無傷()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 1, 1);
            var ally = Place(board, PlayerSide.Player1, 2, 1);
            var enemy = Place(board, PlayerSide.Player2, 3, 1);
            var card = Attack(new AbsoluteRange(new[] { new BoardPosition(1, 1), new BoardPosition(2, 1), new BoardPosition(3, 1) }), 2, friendly: false);

            Use(card, new CardContext(user, board));

            Assert.That(user.Health.Current, Is.EqualTo(Config.MaxHealth));
            Assert.That(ally.Health.Current, Is.EqualTo(Config.MaxHealth));
            Assert.That(enemy.Health.Current, Is.EqualTo(Config.MaxHealth - 2));
        }

        [Test]
        public void 味方への攻撃ありなら範囲に入った駒すべてにダメージ()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 1, 1);
            var ally = Place(board, PlayerSide.Player1, 2, 1);
            var enemy = Place(board, PlayerSide.Player2, 3, 1);
            var card = Attack(new AbsoluteRange(new[] { new BoardPosition(1, 1), new BoardPosition(2, 1), new BoardPosition(3, 1) }), 2, friendly: true);

            Use(card, new CardContext(user, board));

            Assert.That(user.Health.Current, Is.EqualTo(Config.MaxHealth - 2));
            Assert.That(ally.Health.Current, Is.EqualTo(Config.MaxHealth - 2));
            Assert.That(enemy.Health.Current, Is.EqualTo(Config.MaxHealth - 2));
        }

        [Test]
        public void 駒が間にいても範囲の先のマスに届く()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 0, 0);
            Place(board, PlayerSide.Player2, 0, 1);
            var far = Place(board, PlayerSide.Player2, 0, 2);
            var card = Attack(new RelativeRange(new[] { new RangeOffset(2, 0) }), 1);

            Use(card, new CardContext(user, board));

            Assert.That(far.Health.Current, Is.EqualTo(Config.MaxHealth - 1));
        }

        [Test]
        public void 範囲に敵がいなくても使え_コストは消費し何も起きない()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 3, 2);
            var enemy = Place(board, PlayerSide.Player2, 7, 7);
            var card = Attack(new RelativeRange(new[] { new RangeOffset(1, 0) }), 3, cost: 2);
            var cards = HandWith(card, 5, out var turnCost);
            var context = new CardContext(user, board);

            Assert.That(card.CanApply(context), Is.True);
            Assert.That(card.HasTarget(context, new List<BoardPosition>()), Is.False);
            var before = turnCost.Remaining;
            var result = CardActions.TryUse(cards, card, context);

            Assert.That(result, Is.EqualTo(PlayResult.Success));
            Assert.That(turnCost.Remaining, Is.EqualTo(before - 2));
            Assert.That(enemy.Health.Current, Is.EqualTo(Config.MaxHealth));
            Assert.That(user.Health.Current, Is.EqualTo(Config.MaxHealth));
        }

        [Test]
        public void HasTargetは敵がいればtrue_味方だけならFriendlyFireで決まる()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 1, 1);
            var range = new AbsoluteRange(new[] { new BoardPosition(1, 1) });
            var context = new CardContext(user, board);
            var buffer = new List<BoardPosition>();

            Assert.That(Attack(range, friendly: false).HasTarget(context, buffer), Is.False);
            Assert.That(Attack(range, friendly: true).HasTarget(context, buffer), Is.True);
        }

        [Test]
        public void 相対範囲_使った駒が盤上にいなければ範囲は空()
        {
            var board = new GameBoard(Config);
            var user = new Piece(PieceKind.Pawn, PlayerSide.Player1, Config);
            var range = new RelativeRange(new[] { new RangeOffset(1, 0) });

            Assert.That(Positions(range, new CardContext(user, board)), Is.Empty);
        }

        [Test]
        public void 範囲のコンストラクタにnullを渡すと例外()
        {
            Assert.Throws<ArgumentNullException>(() => new RelativeRange(null));
            Assert.Throws<ArgumentNullException>(() => new AbsoluteRange(null));
        }

        [Test]
        public void HasTargetにnullを渡すと例外()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 1, 1);
            var card = Attack(new AbsoluteRange(new BoardPosition[0]));

            Assert.Throws<ArgumentNullException>(() => card.HasTarget(null, new List<BoardPosition>()));
            Assert.Throws<ArgumentNullException>(() => card.HasTarget(new CardContext(user, board), null));
        }
    }
}
