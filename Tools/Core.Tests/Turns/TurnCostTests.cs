using System;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Turns
{
    public class TurnCostTests
    {
        /// <summary>ターン番号をそのまま量にする、増加する決め方のテスト用実装。</summary>
        private sealed class IncreasingSupply : ICostSupply
        {
            public int AmountForTurn(int turn) => turn;
        }

        [Test]
        public void 作成_決め方がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => new TurnCost(null));
        }

        [Test]
        public void 作成_開始前の残りは0()
        {
            Assert.That(new TurnCost(new FixedCostSupply(3)).Remaining, Is.EqualTo(0));
        }

        [Test]
        public void StartTurn_決め方の量が補充される()
        {
            var cost = new TurnCost(new FixedCostSupply(3));

            cost.StartTurn(1);

            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void StartTurn_終えずに始め直すと残りは持ち越さず置き換える()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);

            cost.StartTurn(2);

            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void EndTurn_持ち越せる上限までの残りが次のターンに加わる()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);

            cost.EndTurn(1);
            cost.StartTurn(2);

            Assert.That(cost.Remaining, Is.EqualTo(4));
        }

        [Test]
        public void EndTurn_残りが上限より多ければ上限までしか加わらない()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);

            cost.EndTurn(2);

            cost.StartTurn(2);
            Assert.That(cost.Remaining, Is.EqualTo(5));
        }

        [Test]
        public void EndTurn_残りが上限より少なければ残り全部()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);
            cost.TryPay(3);

            cost.EndTurn(1);
            cost.StartTurn(2);

            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void EndTurn_上限が0なら持ち越さない()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);

            cost.EndTurn(0);
            cost.StartTurn(2);

            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void EndTurn_持ち越した分を使わずに終えてもたまらない()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);
            cost.EndTurn(1);
            cost.StartTurn(2);
            cost.TryPay(3);

            cost.EndTurn(1);
            cost.StartTurn(3);

            Assert.That(cost.Remaining, Is.EqualTo(4));
        }

        [Test]
        public void EndTurn_持ち越した分は1ターンの量を超えて払える()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);
            cost.EndTurn(1);
            cost.StartTurn(2);

            Assert.That(cost.TryPay(4), Is.True);
            Assert.That(cost.Remaining, Is.EqualTo(0));
        }

        [Test]
        public void EndTurn_持ち越す前に始め直しても持ち越しは1度だけ()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);
            cost.EndTurn(1);
            cost.StartTurn(2);

            cost.StartTurn(3);

            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void EndTurn_上限が負なら例外()
        {
            var cost = new TurnCost(new FixedCostSupply(3));

            Assert.Throws<ArgumentOutOfRangeException>(() => cost.EndTurn(-1));
        }

        [Test]
        public void StartTurn_ターンごとに量が変わる決め方に従う()
        {
            var cost = new TurnCost(new IncreasingSupply());

            cost.StartTurn(2);
            Assert.That(cost.Remaining, Is.EqualTo(2));
            cost.StartTurn(5);
            Assert.That(cost.Remaining, Is.EqualTo(5));
        }

        [Test]
        public void StartTurn_ターン番号が1未満なら例外()
        {
            var cost = new TurnCost(new FixedCostSupply(3));

            Assert.Throws<ArgumentOutOfRangeException>(() => cost.StartTurn(0));
        }

        [Test]
        public void StartTurn_決め方が負の量を返したら例外()
        {
            var cost = new TurnCost(new FixedCostSupplyForNegative());

            Assert.Throws<InvalidOperationException>(() => cost.StartTurn(1));
        }

        private sealed class FixedCostSupplyForNegative : ICostSupply
        {
            public int AmountForTurn(int turn) => -1;
        }

        [Test]
        public void TryPay_払える量なら成功し残りが減る()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);

            var ok = cost.TryPay(2);

            Assert.That(ok, Is.True);
            Assert.That(cost.Remaining, Is.EqualTo(1));
        }

        [Test]
        public void TryPay_残りちょうどなら成功し0になる()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);

            Assert.That(cost.TryPay(3), Is.True);
            Assert.That(cost.Remaining, Is.EqualTo(0));
        }

        [Test]
        public void TryPay_足りなければ失敗し残りは変わらない()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);

            var ok = cost.TryPay(4);

            Assert.That(ok, Is.False);
            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void TryPay_負の量は例外()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);

            Assert.Throws<ArgumentOutOfRangeException>(() => cost.TryPay(-1));
        }

        [Test]
        public void CanPay_払えるかだけを返し残りは変えない()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);

            Assert.That(cost.CanPay(3), Is.True);
            Assert.That(cost.CanPay(4), Is.False);
            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void FixedCostSupply_どのターンでも同じ量を返す()
        {
            var supply = new FixedCostSupply(4);

            Assert.That(supply.AmountForTurn(1), Is.EqualTo(4));
            Assert.That(supply.AmountForTurn(10), Is.EqualTo(4));
        }

        [Test]
        public void FixedCostSupply_負の量は例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedCostSupply(-1));
        }

        [Test]
        public void Add_この手番の残りに足す_1ターンの量を超えてもよい()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);

            cost.Add(2);

            Assert.That(cost.Remaining, Is.EqualTo(5));
        }

        [Test]
        public void Add_足した分は次のターンには残らない()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);
            cost.Add(2);

            cost.StartTurn(2);

            Assert.That(cost.Remaining, Is.EqualTo(3));
        }

        [Test]
        public void Add_負の量は例外()
        {
            var cost = new TurnCost(new FixedCostSupply(3));

            Assert.Throws<ArgumentOutOfRangeException>(() => cost.Add(-1));
        }

        [Test]
        public void PaidThisTurn_払った量の合計で_足りずに失敗した分は数えない()
        {
            var cost = new TurnCost(new FixedCostSupply(5));
            cost.StartTurn(1);
            Assert.That(cost.PaidThisTurn, Is.EqualTo(0));

            cost.TryPay(2);
            cost.TryPay(0);
            cost.TryPay(4);
            cost.TryPay(1);

            Assert.That(cost.PaidThisTurn, Is.EqualTo(3));
        }

        [Test]
        public void PaidThisTurn_足した分や持ち越しは数えず_ターンを始めると0に戻る()
        {
            var cost = new TurnCost(new FixedCostSupply(3));
            cost.StartTurn(1);
            cost.Add(2);
            cost.TryPay(4);
            cost.EndTurn(1);

            // 手番を終えても次の StartTurn までは、その手番の合計が読める (相手の手番のあいだに読むため、#120)
            Assert.That(cost.PaidThisTurn, Is.EqualTo(4));

            cost.StartTurn(2);

            Assert.That(cost.PaidThisTurn, Is.EqualTo(0));
            Assert.That(cost.Remaining, Is.EqualTo(4));
        }
    }
}
