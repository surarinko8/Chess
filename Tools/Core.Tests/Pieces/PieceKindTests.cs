using System;
using Chess.Core.Pieces;
using NUnit.Framework;

namespace Chess.Core.Tests.Pieces
{
    public class PieceKindTests
    {
        [Test]
        public void 名前_素材のモデルのオブジェクト名と一致する()
        {
            // 表示 (#24) で chess.blend のオブジェクト名と対応付けるため、名前と並びを固定する。
            var expected = new[] { "Pawn", "Knight", "Bishop", "Rook", "Queen", "King" };

            Assert.That(Enum.GetNames(typeof(PieceKind)), Is.EqualTo(expected));
        }
    }
}
