using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>駒の色 (先攻なら白、後攻なら黒) の対応 (<see cref="PieceColorRule"/>) のテスト (Issue #104)。</summary>
    public class PieceColorRuleTests
    {
        [Test]
        public void IsWhite_先攻の人の駒は白()
        {
            Assert.That(PieceColorRule.IsWhite(PlayerSide.Player1, PlayerSide.Player1), Is.True);
            Assert.That(PieceColorRule.IsWhite(PlayerSide.Player2, PlayerSide.Player2), Is.True);
        }

        [Test]
        public void IsWhite_後攻の人の駒は黒()
        {
            Assert.That(PieceColorRule.IsWhite(PlayerSide.Player2, PlayerSide.Player1), Is.False);
            Assert.That(PieceColorRule.IsWhite(PlayerSide.Player1, PlayerSide.Player2), Is.False);
        }
    }
}
