using System;
using Chess.Core.Pieces;
using NUnit.Framework;

namespace Chess.Core.Tests.Pieces
{
    public class PieceAbilitiesTests
    {
        [Test]
        public void CostCarryLimit_ナイトだけ1でほかは0()
        {
            Assert.That(PieceKind.Knight.CostCarryLimit(), Is.EqualTo(1));
            foreach (var kind in new[] { PieceKind.Pawn, PieceKind.Bishop, PieceKind.Rook, PieceKind.Queen, PieceKind.King })
            {
                Assert.That(kind.CostCarryLimit(), Is.EqualTo(0), kind.ToString());
            }
        }

        [Test]
        public void CostCarryLimit_定義されていない駒なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ((PieceKind)99).CostCarryLimit());
        }
    }
}
