using System;
using Chess.Core.Config;
using Chess.Core.Health;
using Chess.Core.Results;
using NUnit.Framework;

namespace Chess.Core.Tests.Results
{
    public class MatchJudgeTests
    {
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>指定の量のダメージを受けた体力を作る。0 ならダメージなし。</summary>
        private static PieceHealth Damaged(int amount)
        {
            var health = new PieceHealth(Config);
            if (amount > 0)
            {
                health.Damage(amount);
            }
            return health;
        }

        [Test]
        public void 両者とも体力が残り打ち切り前なら試合は続く()
        {
            var result = MatchJudge.Judge(Damaged(5), Damaged(3), turnLimitReached: false);

            Assert.That(result.Outcome, Is.EqualTo(MatchOutcome.InProgress));
            Assert.That(result.Reason, Is.EqualTo(MatchEndReason.None));
            Assert.That(result.IsOver, Is.False);
        }

        [Test]
        public void 体力0_2Pの駒の体力が0なら1Pの勝ち()
        {
            var result = MatchJudge.Judge(Damaged(19), Damaged(20), turnLimitReached: false);

            Assert.That(result.Outcome, Is.EqualTo(MatchOutcome.Player1Won));
            Assert.That(result.Reason, Is.EqualTo(MatchEndReason.PieceDefeated));
            Assert.That(result.IsOver, Is.True);
        }

        [Test]
        public void 体力0_1Pの駒の体力が0なら2Pの勝ち()
        {
            var result = MatchJudge.Judge(Damaged(20), Damaged(0), turnLimitReached: false);

            Assert.That(result.Outcome, Is.EqualTo(MatchOutcome.Player2Won));
            Assert.That(result.Reason, Is.EqualTo(MatchEndReason.PieceDefeated));
        }

        [Test]
        public void 体力0_両方同時に0なら引き分け()
        {
            var result = MatchJudge.Judge(Damaged(20), Damaged(25), turnLimitReached: false);

            Assert.That(result.Outcome, Is.EqualTo(MatchOutcome.Draw));
            Assert.That(result.Reason, Is.EqualTo(MatchEndReason.PieceDefeated));
        }

        [Test]
        public void 体力0_打ち切りと重なっても体力0の決着を優先する()
        {
            // 2P の駒は 1P の駒より削られていないが、1P の駒が 0 なので最低値の比較はしない。
            var result = MatchJudge.Judge(Damaged(20), Damaged(1), turnLimitReached: true);

            Assert.That(result.Outcome, Is.EqualTo(MatchOutcome.Player2Won));
            Assert.That(result.Reason, Is.EqualTo(MatchEndReason.PieceDefeated));
        }

        [Test]
        public void 打ち切り_相手の駒をより低くまで削った1Pの勝ち()
        {
            var result = MatchJudge.Judge(Damaged(5), Damaged(12), turnLimitReached: true);

            Assert.That(result.Outcome, Is.EqualTo(MatchOutcome.Player1Won));
            Assert.That(result.Reason, Is.EqualTo(MatchEndReason.TurnLimit));
        }

        [Test]
        public void 打ち切り_相手の駒をより低くまで削った2Pの勝ち()
        {
            var result = MatchJudge.Judge(Damaged(12), Damaged(5), turnLimitReached: true);

            Assert.That(result.Outcome, Is.EqualTo(MatchOutcome.Player2Won));
            Assert.That(result.Reason, Is.EqualTo(MatchEndReason.TurnLimit));
        }

        [Test]
        public void 打ち切り_今の体力ではなく試合中の最低値で比べる()
        {
            // 1P の駒は 2 まで削られたあと 18 まで回復した。2P の駒は 10 まで削られたまま。
            // 今の体力 (18 と 10) なら 1P の勝ちだが、最低値 (2 と 10) では 2P の勝ち。
            var player1 = Damaged(18);
            player1.Heal(16);
            var player2 = Damaged(10);

            var result = MatchJudge.Judge(player1, player2, turnLimitReached: true);

            Assert.That(result.Outcome, Is.EqualTo(MatchOutcome.Player2Won));
        }

        [Test]
        public void 打ち切り_最低値が同じなら引き分け()
        {
            var player1 = Damaged(7);
            player1.Heal(3);
            var player2 = Damaged(7);

            var result = MatchJudge.Judge(player1, player2, turnLimitReached: true);

            Assert.That(result.Outcome, Is.EqualTo(MatchOutcome.Draw));
            Assert.That(result.Reason, Is.EqualTo(MatchEndReason.TurnLimit));
        }

        [Test]
        public void 打ち切り_どちらも削られていなければ引き分け()
        {
            var result = MatchJudge.Judge(Damaged(0), Damaged(0), turnLimitReached: true);

            Assert.That(result.Outcome, Is.EqualTo(MatchOutcome.Draw));
        }

        [Test]
        public void 体力がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => MatchJudge.Judge(null, Damaged(0), false));
            Assert.Throws<ArgumentNullException>(() => MatchJudge.Judge(Damaged(0), null, false));
        }
    }
}
