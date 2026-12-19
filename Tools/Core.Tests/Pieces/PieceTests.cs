using System;
using Chess.Core.Config;
using Chess.Core.Pieces;
using NUnit.Framework;

namespace Chess.Core.Tests.Pieces
{
    public class PieceTests
    {
        private static GameConfig Config(int hp = 7) => new GameConfig(5, 4, hp, 30, false);

        [Test]
        public void 作成_種類と持ち主を保持する()
        {
            var piece = new Piece(PieceKind.Knight, PlayerSide.Player2, Config());

            Assert.That(piece.Kind, Is.EqualTo(PieceKind.Knight));
            Assert.That(piece.Owner, Is.EqualTo(PlayerSide.Player2));
        }

        [Test]
        public void 作成_体力はGameConfigの最大体力で始まる()
        {
            var piece = new Piece(PieceKind.Pawn, PlayerSide.Player1, Config(hp: 7));

            Assert.That(piece.Health.Max, Is.EqualTo(7));
            Assert.That(piece.Health.Current, Is.EqualTo(7));
        }

        [Test]
        public void 体力_ダメージは駒ごとに別々に減る()
        {
            var config = Config(hp: 7);
            var a = new Piece(PieceKind.Rook, PlayerSide.Player1, config);
            var b = new Piece(PieceKind.Rook, PlayerSide.Player2, config);

            a.Health.Damage(3);

            Assert.That(a.Health.Current, Is.EqualTo(4));
            Assert.That(b.Health.Current, Is.EqualTo(7));
        }

        [Test]
        public void 作成_設定がnullなら例外()
        {
            Assert.Throws<ArgumentNullException>(() => new Piece(PieceKind.King, PlayerSide.Player1, null));
        }

        [Test]
        public void 作成_定義されていない種類は例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Piece((PieceKind)99, PlayerSide.Player1, Config()));
        }

        [Test]
        public void 作成_定義されていない持ち主は例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Piece(PieceKind.King, (PlayerSide)99, Config()));
        }
    }
}
