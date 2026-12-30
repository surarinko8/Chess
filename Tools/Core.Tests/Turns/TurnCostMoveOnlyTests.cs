using System;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Turns
{
    /// <summary>
    /// 手番のコストの「通常の移動にだけ使える残り」(追い風、#135、docs/decisions/0037) のテスト
    /// 移動は先にこの残りから払い、足りない分を共用の残りから払う 手番の終わりに 0 に戻り、持ち越さない
    /// </summary>
    public class TurnCostMoveOnlyTests
    {
        /// <summary>1 ターンの量を決めて、1 ターン目を始めたコストを作る</summary>
        private static TurnCost Started(int amount)
        {
            var cost = new TurnCost(new FixedCostSupply(amount));
            cost.StartTurn(1);
            return cost;
        }

        [Test]
        public void AddMoveOnly_移動にだけ使える残りが増え_共用の残りは変わらない()
        {
            var cost = Started(3);

            cost.AddMoveOnly(2);

            Assert.That(cost.MoveOnlyRemaining, Is.EqualTo(2));
            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void AddMoveOnly_負の量なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Started(3).AddMoveOnly(-1));
        }

        [Test]
        public void CanPay_移動にだけ使える残りはドローとカードの支払いに含めない()
        {
            var cost = Started(0);
            cost.AddMoveOnly(2);

            Assert.That(cost.CanPay(1), Is.False);
            Assert.That(cost.TryPay(1), Is.False);
            Assert.That(cost.MoveOnlyRemaining, Is.EqualTo(2));
        }

        [Test]
        public void CanPayMove_共用と移動にだけ使える残りの合計まで払える()
        {
            var cost = Started(1);
            cost.AddMoveOnly(2);

            Assert.That(cost.CanPayMove(3), Is.True);
            Assert.That(cost.CanPayMove(4), Is.False);
        }

        [Test]
        public void TryPayMove_先に移動にだけ使える残りから払い_足りない分を共用から払う()
        {
            var cost = Started(5);
            cost.AddMoveOnly(2);

            Assert.That(cost.TryPayMove(3, out var paidFromShared), Is.True);

            Assert.That(paidFromShared, Is.EqualTo(1));
            Assert.That(cost.MoveOnlyRemaining, Is.EqualTo(0));
            Assert.That(cost.Remaining, Is.EqualTo(4));
            // 払った合計には共用から払った分だけを数える (足音の代償・浪費の報いの数え方、docs/decisions/0037)
            Assert.That(cost.PaidThisTurn, Is.EqualTo(1));
        }

        [Test]
        public void TryPayMove_移動にだけ使える残りで足りれば共用は減らない()
        {
            var cost = Started(5);
            cost.AddMoveOnly(2);

            Assert.That(cost.TryPayMove(2, out var paidFromShared), Is.True);

            Assert.That(paidFromShared, Is.EqualTo(0));
            Assert.That(cost.MoveOnlyRemaining, Is.EqualTo(0));
            Assert.That(cost.Remaining, Is.EqualTo(5));
            Assert.That(cost.PaidThisTurn, Is.EqualTo(0));
        }

        [Test]
        public void TryPayMove_足りなければ何も変えない()
        {
            var cost = Started(1);
            cost.AddMoveOnly(1);

            Assert.That(cost.TryPayMove(3, out var paidFromShared), Is.False);

            Assert.That(paidFromShared, Is.EqualTo(0));
            Assert.That(cost.MoveOnlyRemaining, Is.EqualTo(1));
            Assert.That(cost.Remaining, Is.EqualTo(1));
        }

        [Test]
        public void TryPayMove_負の量なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Started(3).TryPayMove(-1, out _));
        }

        [Test]
        public void EndTurn_移動にだけ使える残りは0に戻り持ち越さない()
        {
            var cost = new TurnCost(new FixedCostSupply(0));
            cost.StartTurn(1);
            cost.AddMoveOnly(2);

            cost.EndTurn(1);
            Assert.That(cost.MoveOnlyRemaining, Is.EqualTo(0));
            cost.StartTurn(2);

            Assert.That(cost.Remaining, Is.EqualTo(0));
            Assert.That(cost.MoveOnlyRemaining, Is.EqualTo(0));
        }

        [Test]
        public void StartTurn_移動にだけ使える残りを0に戻す()
        {
            var cost = Started(3);
            cost.AddMoveOnly(2);

            cost.StartTurn(2);

            Assert.That(cost.MoveOnlyRemaining, Is.EqualTo(0));
        }
    }
}
