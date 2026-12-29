using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Timings;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// 攻撃カードの部品のテスト (#108、docs/decisions/0026)
    /// ダメージの決め方 (固定・条件で足す)、使うあいだの記録 (敵に当たったか)、条件つきの部品、攻撃のあとに部品を並べた攻撃カード
    /// </summary>
    public class AttackPartsTests
    {
        /// <summary>8×8 の標準の設定</summary>
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>手札を埋めるだけのカード</summary>
        private static Card Filler => CardEffectTests.Filler;

        /// <summary>1P の駒</summary>
        private Piece _piece1;

        /// <summary>2P の駒</summary>
        private Piece _piece2;

        /// <summary>決まった答えを返す条件</summary>
        private sealed class FixedCondition : CardCondition
        {
            /// <summary>返す答え</summary>
            private readonly bool _met;

            /// <summary>返す答えを決めて作る</summary>
            public FixedCondition(bool met)
            {
                _met = met;
            }

            /// <summary>決まった答えを返す</summary>
            public override bool IsMet(CardContext context) => _met;
        }

        /// <summary>実行されたら記録する部品 与えられるかもテストから切り替えられる</summary>
        private sealed class LogEffect : CardEffect
        {
            /// <summary>実行された回数</summary>
            public int Applied;

            /// <summary>CanApply の答え</summary>
            public bool Applicable = true;

            /// <summary>Applicable を返す</summary>
            public override bool CanApply(CardContext context) => Applicable;

            /// <summary>回数を数える</summary>
            protected override void Apply(CardContext context)
            {
                Applied++;
            }
        }

        /// <summary>実行されたときの場面の記録 (敵に当たったか) を読む部品</summary>
        private sealed class HitProbeEffect : CardEffect
        {
            /// <summary>読んだ値 実行されていなければ null</summary>
            public bool? Seen;

            /// <summary>記録を読む</summary>
            protected override void Apply(CardContext context)
            {
                Seen = context.HasHitEnemy;
            }
        }

        /// <summary>ダメージを与えるときに量を 0 にする処理</summary>
        private sealed class ZeroDamageRule : TimingRule
        {
            /// <summary>量を 0 にする</summary>
            public override void OnDealDamage(DamageArgs args)
            {
                args.Amount = 0;
            }
        }

        /// <summary>駒を置き、その駒の場面を作る</summary>
        private static Piece Place(GameBoard board, PlayerSide owner, int x, int y)
        {
            var piece = new Piece(PieceKind.Pawn, owner, Config);
            board.Place(piece, new BoardPosition(x, y));
            return piece;
        }

        /// <summary>同じカードを count 枚手札に持ち、十分なコストがある手札を作る</summary>
        private static PlayerCards<Card> HandWith(Card card, int count)
        {
            var pile = new DeckPile<Card>(Enumerable.Repeat(card, count), new Random(1));
            var turnCost = new TurnCost(new FixedCostSupply(10));
            turnCost.StartTurn(1);
            var cards = new PlayerCards<Card>(pile, turnCost, Config);
            cards.StartTurn();
            cards.DrawFree(count);
            return cards;
        }

        /// <summary>1P (キング) を p1、2P (クイーン) を p2 に置き、1P が先攻の試合を始める 1P の手札の末尾に card が入る</summary>
        private Match<Card> MakeStarted(Card card, BoardPosition p1, BoardPosition p2, params TimingRule[] rules)
        {
            var board = new GameBoard(Config);
            _piece1 = new Piece(PieceKind.King, PlayerSide.Player1, Config);
            _piece2 = new Piece(PieceKind.Queen, PlayerSide.Player2, Config);
            board.Place(_piece1, p1);
            board.Place(_piece2, p2);
            var match = new Match<Card>(Config, board, _piece1, _piece2,
                new DeckPile<Card>(Enumerable.Repeat(Filler, 10).Append(card), new CardEffectTests.NoShuffleRandom()),
                new DeckPile<Card>(Enumerable.Repeat(Filler, 10), new CardEffectTests.NoShuffleRandom()),
                new FixedCostSupply(10), PlayerSide.Player1, rules);
            match.Start();
            return match;
        }

        /// <summary>(x, y) のマスだけの絶対範囲</summary>
        private static AttackRange At(int x, int y) => new AbsoluteRange(new[] { new BoardPosition(x, y) });

        // ---- ダメージの決め方 ----

        [Test]
        public void 固定のダメージ_いつも同じ量を返す()
        {
            var board = new GameBoard(Config);
            var context = new CardContext(Place(board, PlayerSide.Player1, 3, 3), board);

            var damage = new FixedDamage(4);

            Assert.That(damage.Amount, Is.EqualTo(4));
            Assert.That(damage.GetAmount(context), Is.EqualTo(4));
        }

        [Test]
        public void 固定のダメージ_1未満なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedDamage(0));
        }

        [Test]
        public void 条件で足すダメージ_条件を満たせば足し_満たさなければ元のまま()
        {
            var board = new GameBoard(Config);
            var context = new CardContext(Place(board, PlayerSide.Player1, 3, 3), board);

            Assert.That(new BonusDamage(new FixedDamage(2), new FixedCondition(true), 2).GetAmount(context), Is.EqualTo(4));
            Assert.That(new BonusDamage(new FixedDamage(2), new FixedCondition(false), 2).GetAmount(context), Is.EqualTo(2));
        }

        [Test]
        public void 条件で足すダメージ_引数がnullか足す量が1未満なら例外()
        {
            Assert.Throws<ArgumentNullException>(() => new BonusDamage(null, new FixedCondition(true), 2));
            Assert.Throws<ArgumentNullException>(() => new BonusDamage(new FixedDamage(2), null, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BonusDamage(new FixedDamage(2), new FixedCondition(true), 0));
        }

        [Test]
        public void 攻撃の部品_決め方が返したダメージを範囲の敵に与える()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 3, 3);
            var enemy = Place(board, PlayerSide.Player2, 3, 5);
            var card = new AttackCard("仮", 1, DeckType.Common, At(3, 5), new BonusDamage(new FixedDamage(2), new FixedCondition(true), 3), false);
            var context = new CardContext(user, board);

            Assert.That(card.GetDamage(context), Is.EqualTo(5));
            Assert.That(CardActions.TryUse(HandWith(card, 1), card, context), Is.EqualTo(PlayResult.Success));

            Assert.That(enemy.Health.Current, Is.EqualTo(Config.MaxHealth - 5));
        }

        [Test]
        public void 攻撃カードのダメージの決め方がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => new AttackCard("仮", 1, DeckType.Common, At(0, 0), (AttackDamage)null, false));
        }

        // ---- 使うあいだの記録 ----

        [Test]
        public void 記録_範囲に敵の駒がいれば当たったと書き_後の部品が読める()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 3, 3);
            Place(board, PlayerSide.Player2, 3, 5);
            var probe = new HitProbeEffect();
            var card = new SpecialCard("仮", 1, DeckType.Common, new CardEffect[] { new AttackEffect(At(3, 5), 2, false), probe });

            CardActions.TryUse(HandWith(card, 1), card, new CardContext(user, board));

            Assert.That(probe.Seen, Is.True);
        }

        [Test]
        public void 記録_範囲に敵がいなければ当たっていない()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 3, 3);
            Place(board, PlayerSide.Player2, 0, 0);
            var probe = new HitProbeEffect();
            var card = new SpecialCard("仮", 1, DeckType.Common, new CardEffect[] { new AttackEffect(At(3, 5), 2, false), probe });

            CardActions.TryUse(HandWith(card, 1), card, new CardContext(user, board));

            Assert.That(probe.Seen, Is.False);
        }

        [Test]
        public void 記録_自分の駒にだけ当たったときは敵に当たっていない()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 3, 3);
            Place(board, PlayerSide.Player2, 0, 0);
            var probe = new HitProbeEffect();
            var card = new SpecialCard("仮", 1, DeckType.Common, new CardEffect[] { new AttackEffect(At(3, 3), 2, true), probe });

            CardActions.TryUse(HandWith(card, 1), card, new CardContext(user, board));

            Assert.That(user.Health.Current, Is.EqualTo(Config.MaxHealth - 2));
            Assert.That(probe.Seen, Is.False);
        }

        [Test]
        public void 記録_同じ場面で使い直すと前に使ったときの記録は消えている()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 3, 3);
            var enemy = Place(board, PlayerSide.Player2, 3, 5);
            var probe = new HitProbeEffect();
            var card = new SpecialCard("仮", 1, DeckType.Common, new CardEffect[] { probe, new AttackEffect(At(3, 5), 2, false) });
            var hand = HandWith(card, 2);
            var context = new CardContext(user, board);
            CardActions.TryUse(hand, card, context);
            Assert.That(context.HasHitEnemy, Is.True);
            board.TryMoveTo(enemy, new BoardPosition(0, 7));

            CardActions.TryUse(hand, card, context);

            // 2 回目は攻撃の前に読むので、1 回目の記録が残っていれば true になる
            Assert.That(probe.Seen, Is.False);
            Assert.That(context.HasHitEnemy, Is.False);
        }

        // ---- 条件つきの部品 ----

        [Test]
        public void 条件つきの部品_条件を満たすときだけ中の部品を実行する()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 3, 3);
            var met = new LogEffect();
            var notMet = new LogEffect();
            var card = new SpecialCard("仮", 1, DeckType.Common, new CardEffect[]
            {
                new ConditionalEffect(new FixedCondition(true), met), new ConditionalEffect(new FixedCondition(false), notMet),
            });

            CardActions.TryUse(HandWith(card, 1), card, new CardContext(user, board));

            Assert.That(met.Applied, Is.EqualTo(1));
            Assert.That(notMet.Applied, Is.EqualTo(0));
        }

        [Test]
        public void 条件つきの部品_条件を満たしても中の部品が実行できなければ実行しないがカードは使える()
        {
            // 条件は使う前にはわからない (当たったかは攻撃のあとに決まる) ので、使えるかには中の部品を数えない
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 3, 3);
            var inner = new LogEffect { Applicable = false };
            var card = new SpecialCard("仮", 1, DeckType.Common, new CardEffect[] { new ConditionalEffect(new FixedCondition(true), inner) });
            var context = new CardContext(user, board);

            Assert.That(card.CanApply(context), Is.True);
            Assert.That(CardActions.TryUse(HandWith(card, 1), card, context), Is.EqualTo(PlayResult.Success));
            Assert.That(inner.Applied, Is.EqualTo(0));
        }

        [Test]
        public void 条件つきの部品_引数がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => new ConditionalEffect(null, new LogEffect()));
            Assert.Throws<ArgumentNullException>(() => new ConditionalEffect(new FixedCondition(true), null));
        }

        [Test]
        public void 敵に当たった条件_当たったら回復の部品を実行する()
        {
            var board = new GameBoard(Config);
            var user = Place(board, PlayerSide.Player1, 3, 3);
            Place(board, PlayerSide.Player2, 3, 5);
            user.Health.Damage(5);
            var card = new SpecialCard("仮", 1, DeckType.Common, new CardEffect[]
            {
                new AttackEffect(At(3, 5), 2, false), new ConditionalEffect(new HitEnemyCondition(), new HealEffect(2)),
            });

            CardActions.TryUse(HandWith(card, 1), card, new CardContext(user, board));

            Assert.That(user.Health.Current, Is.EqualTo(Config.MaxHealth - 3));
        }

        [Test]
        public void 敵に当たった条件_ダメージがタイミングで0に減っても当たったとみなす()
        {
            // 「当たった」は範囲に敵の駒がいてダメージの対象になったこと (ユーザーの判断、#108)
            var card = new AttackCard("仮", 1, DeckType.Common, At(3, 5), new FixedDamage(2), false,
                new CardEffect[] { new ConditionalEffect(new HitEnemyCondition(), new HealEffect(2)) });
            var match = MakeStarted(card, new BoardPosition(3, 3), new BoardPosition(3, 5), new ZeroDamageRule());
            _piece1.Health.Damage(5);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece2.Health.Current, Is.EqualTo(Config.MaxHealth));
            Assert.That(_piece1.Health.Current, Is.EqualTo(Config.MaxHealth - 3));
        }

        [Test]
        public void この手番に移動した条件_試合の外の場面では例外()
        {
            var board = new GameBoard(Config);
            var context = new CardContext(Place(board, PlayerSide.Player1, 3, 3), board);

            Assert.Throws<InvalidOperationException>(() => new MovedThisTurnCondition().IsMet(context));
        }

        [Test]
        public void この手番に移動した条件_試合の中で自分の駒が動いていればtrue()
        {
            var card = new AttackCard("仮", 1, DeckType.Common, At(0, 0), new BonusDamage(new FixedDamage(2), new MovedThisTurnCondition(), 2), false);
            var match = MakeStarted(card, new BoardPosition(3, 2), new BoardPosition(3, 7));
            var player = match.GetPlayer(PlayerSide.Player1);
            var context = new CardContext(card, player, match.GetPlayer(PlayerSide.Player2), match.Board);
            Assert.That(new MovedThisTurnCondition().IsMet(context), Is.False);

            match.TryMove(PlayerSide.Player1, Direction.Up);

            Assert.That(new MovedThisTurnCondition().IsMet(context), Is.True);
            Assert.That(card.GetDamage(context), Is.EqualTo(4));
        }

        // ---- 攻撃のあとに部品を並べた攻撃カード ----

        [Test]
        public void 攻撃カード_攻撃の部品を先頭にして後ろに部品を並べられる()
        {
            var heal = new HealEffect(2);
            var card = new AttackCard("仮", 1, DeckType.Common, At(3, 5), new FixedDamage(2), false, new CardEffect[] { heal });

            Assert.That(card.Effects.Count, Is.EqualTo(2));
            Assert.That(card.Effects[0], Is.InstanceOf<AttackEffect>());
            Assert.That(card.Effects[1], Is.SameAs(heal));
            Assert.That(card.Kind, Is.EqualTo(CardKind.Attack));
        }

        [Test]
        public void 攻撃カード_後ろに並べる部品がnullかnullを含めば例外()
        {
            Assert.Throws<ArgumentNullException>(() => new AttackCard("仮", 1, DeckType.Common, At(0, 0), new FixedDamage(2), false, null));
            Assert.Throws<ArgumentException>(() => new AttackCard("仮", 1, DeckType.Common, At(0, 0), new FixedDamage(2), false, new CardEffect[] { null }));
        }
    }
}
