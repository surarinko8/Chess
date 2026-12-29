using Chess.Core.Results;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>試合の結果の表示 (<see cref="ResultState"/>) の文字列のテスト (Issue #82)。</summary>
    public class ResultStateTests
    {
        [Test]
        public void 見出し_勝った側と引き分けが出る()
        {
            Assert.That(Make(MatchOutcome.Player1Won, MatchEndReason.PieceDefeated).TitleText(), Is.EqualTo("1P の勝ち"));
            Assert.That(Make(MatchOutcome.Player2Won, MatchEndReason.PieceDefeated).TitleText(), Is.EqualTo("2P の勝ち"));
            Assert.That(Make(MatchOutcome.Draw, MatchEndReason.TurnLimit).TitleText(), Is.EqualTo("引き分け"));
        }

        [Test]
        public void 体力0で勝ったとき_理由に体力が0になったことが出る()
        {
            ResultState state = Make(MatchOutcome.Player1Won, MatchEndReason.PieceDefeated, 20, 0);
            Assert.That(state.ReasonText(), Is.EqualTo("2P の駒の体力が 0 になりました"));
            Assert.That(state.DetailText(), Is.EqualTo(string.Empty));
        }

        [Test]
        public void 同時に体力0のとき_理由に両方の体力が0になったことが出る()
        {
            ResultState state = Make(MatchOutcome.Draw, MatchEndReason.PieceDefeated, 0, 0);
            Assert.That(state.ReasonText(), Is.EqualTo("両方の駒の体力が同時に 0 になりました"));
        }

        [Test]
        public void 打ち切りで勝ったとき_ターン数と最低値が出る()
        {
            ResultState state = Make(MatchOutcome.Player1Won, MatchEndReason.TurnLimit, 12, 7);
            Assert.That(state.ReasonText(), Is.EqualTo("15 ターンで決着しなかったので、体力の最低値を比べました"));
            Assert.That(state.DetailText(), Is.EqualTo("体力の最低値  1P: 12 / 2P: 7"));
        }

        [Test]
        public void 打ち切りで最低値が同じとき_引き分けの理由が出る()
        {
            ResultState state = Make(MatchOutcome.Draw, MatchEndReason.TurnLimit, 9, 9);
            Assert.That(state.ReasonText(), Is.EqualTo("15 ターンで決着せず、体力の最低値が同じでした"));
            Assert.That(state.DetailText(), Is.EqualTo("体力の最低値  1P: 9 / 2P: 9"));
        }

        [Test]
        public void 同じ値なら等しい()
        {
            Assert.That(Make(MatchOutcome.Draw, MatchEndReason.TurnLimit, 9, 9).Equals(Make(MatchOutcome.Draw, MatchEndReason.TurnLimit, 9, 9)), Is.True);
            Assert.That(Make(MatchOutcome.Draw, MatchEndReason.TurnLimit, 9, 9).Equals(Make(MatchOutcome.Draw, MatchEndReason.TurnLimit, 9, 8)), Is.False);
        }

        private static ResultState Make(MatchOutcome outcome, MatchEndReason reason, int lowest1 = 20, int lowest2 = 20)
        {
            return new ResultState(new MatchResult(outcome, reason), 15, lowest1, lowest2);
        }
    }
}
