using System;
using System.Collections.Generic;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Turns
{
    public class TurnOrderTests
    {
        /// <summary>Next の結果を決めた並びで返す乱数。どちらが白になるかをシードに頼らず固定する。</summary>
        private sealed class FixedRandom : Random
        {
            private readonly Queue<int> _values;

            public FixedRandom(params int[] values)
            {
                _values = new Queue<int>(values);
            }

            public override int Next(int maxValue) => _values.Dequeue();
        }

        [Test]
        public void 作成_先攻が手番を持ち1ターン目から始まる()
        {
            var order = new TurnOrder(PlayerSide.Player2, 15);

            Assert.That(order.FirstPlayer, Is.EqualTo(PlayerSide.Player2));
            Assert.That(order.SecondPlayer, Is.EqualTo(PlayerSide.Player1));
            Assert.That(order.ActivePlayer, Is.EqualTo(PlayerSide.Player2));
            Assert.That(order.TurnNumber, Is.EqualTo(1));
            Assert.That(order.TurnLimit, Is.EqualTo(15));
            Assert.That(order.IsFinished, Is.False);
        }

        [Test]
        public void 作成_ターン数が0以下なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TurnOrder(PlayerSide.Player1, 0));
        }

        [Test]
        public void 作成_定義されていない先攻なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TurnOrder((PlayerSide)5, 15));
        }

        [Test]
        public void 先攻の抽選_乱数の結果で白になる方が決まる()
        {
            Assert.That(TurnOrder.ChooseFirstPlayer(new FixedRandom(0)), Is.EqualTo(PlayerSide.Player1));
            Assert.That(TurnOrder.ChooseFirstPlayer(new FixedRandom(1)), Is.EqualTo(PlayerSide.Player2));
        }

        [Test]
        public void 先攻の抽選_乱数がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => TurnOrder.ChooseFirstPlayer(null));
        }

        [Test]
        public void 先攻後攻_乱数の結果で白になった方が先攻()
        {
            Assert.That(TurnOrder.CreateRandom(new FixedRandom(0), 15).FirstPlayer, Is.EqualTo(PlayerSide.Player1));
            Assert.That(TurnOrder.CreateRandom(new FixedRandom(1), 15).FirstPlayer, Is.EqualTo(PlayerSide.Player2));
        }

        [Test]
        public void 先攻後攻_同じシードなら同じ結果になる()
        {
            for (var seed = 0; seed < 20; seed++)
            {
                var a = TurnOrder.CreateRandom(new Random(seed), 15);
                var b = TurnOrder.CreateRandom(new Random(seed), 15);
                Assert.That(a.FirstPlayer, Is.EqualTo(b.FirstPlayer), $"seed {seed}");
            }
        }

        [Test]
        public void 先攻後攻_シードによって1Pと2Pのどちらも先攻になる()
        {
            var firsts = new HashSet<PlayerSide>();
            for (var seed = 0; seed < 20; seed++)
            {
                firsts.Add(TurnOrder.CreateRandom(new Random(seed), 15).FirstPlayer);
            }
            Assert.That(firsts, Is.EquivalentTo(new[] { PlayerSide.Player1, PlayerSide.Player2 }));
        }

        [Test]
        public void 先攻後攻_乱数がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => TurnOrder.CreateRandom(null, 15));
        }

        [Test]
        public void 手番を終えると相手の手番になる()
        {
            var order = new TurnOrder(PlayerSide.Player1, 15);

            order.EndTurn();

            Assert.That(order.ActivePlayer, Is.EqualTo(PlayerSide.Player2));
            Assert.That(order.TurnNumber, Is.EqualTo(1));
        }

        [Test]
        public void ターンの数え方_先攻と後攻が1回ずつ手番を行うと次のターンになる()
        {
            var order = new TurnOrder(PlayerSide.Player2, 15);

            order.EndTurn();
            order.EndTurn();

            Assert.That(order.ActivePlayer, Is.EqualTo(PlayerSide.Player2));
            Assert.That(order.TurnNumber, Is.EqualTo(2));
        }

        [Test]
        public void ターンの数え方_各自15回ずつの手番を行うと終わる()
        {
            var order = new TurnOrder(PlayerSide.Player1, 15);

            // 合わせて 29 手番では、まだ後攻の 15 回目の手番が残っている。
            for (var i = 0; i < 29; i++)
            {
                order.EndTurn();
            }
            Assert.That(order.IsFinished, Is.False);
            Assert.That(order.TurnNumber, Is.EqualTo(15));
            Assert.That(order.ActivePlayer, Is.EqualTo(PlayerSide.Player2));

            order.EndTurn();

            Assert.That(order.IsFinished, Is.True);
            Assert.That(order.TurnNumber, Is.EqualTo(15));
        }

        [Test]
        public void ターンの数え方_終わったあとに手番を終えると例外()
        {
            var order = new TurnOrder(PlayerSide.Player1, 1);
            order.EndTurn();
            order.EndTurn();

            Assert.Throws<InvalidOperationException>(() => order.EndTurn());
            Assert.That(order.TurnNumber, Is.EqualTo(1));
        }
    }
}
