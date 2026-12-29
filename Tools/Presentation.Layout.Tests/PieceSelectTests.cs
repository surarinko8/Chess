using System;
using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using NUnit.Framework;

namespace Chess.Presentation.Layout.Tests
{
    /// <summary>駒の選択の画面 (Issue #83) の取り決め (<see cref="PieceCatalog"/>、<see cref="PieceSelectState"/>、<see cref="SelectionHandoff"/>) のテスト</summary>
    public class PieceSelectTests
    {
        [Test]
        public void 一覧_6種類の駒が仕様の順で並ぶ()
        {
            Assert.That(PieceCatalog.All.Count, Is.EqualTo(6));
            Assert.That(PieceCatalog.All[0].Kind, Is.EqualTo(PieceKind.Pawn));
            Assert.That(PieceCatalog.All[1].Kind, Is.EqualTo(PieceKind.Knight));
            Assert.That(PieceCatalog.All[2].Kind, Is.EqualTo(PieceKind.Bishop));
            Assert.That(PieceCatalog.All[3].Kind, Is.EqualTo(PieceKind.Rook));
            Assert.That(PieceCatalog.All[4].Kind, Is.EqualTo(PieceKind.Queen));
            Assert.That(PieceCatalog.All[5].Kind, Is.EqualTo(PieceKind.King));
        }

        [Test]
        public void 一覧_駒ごとの名前とデッキタイプが仕様どおり()
        {
            Assert.That(PieceCatalog.Get(PieceKind.Pawn).Name, Is.EqualTo("ポーン"));
            Assert.That(PieceCatalog.Get(PieceKind.Pawn).DeckType, Is.EqualTo("コンボ"));
            Assert.That(PieceCatalog.Get(PieceKind.Knight).DeckType, Is.EqualTo("ミッドレンジ"));
            Assert.That(PieceCatalog.Get(PieceKind.Bishop).DeckType, Is.EqualTo("コントロール"));
            Assert.That(PieceCatalog.Get(PieceKind.Rook).DeckType, Is.EqualTo("アグロ"));
            Assert.That(PieceCatalog.Get(PieceKind.Queen).DeckType, Is.EqualTo("コントロール (妨害)"));
            Assert.That(PieceCatalog.Get(PieceKind.King).DeckType, Is.EqualTo("ランプ"));
        }

        [Test]
        public void 一覧_全部の駒に戦い方の文がある()
        {
            foreach (PieceProfile profile in PieceCatalog.All)
            {
                Assert.That(profile.PlayStyle, Is.Not.Empty, profile.Kind.ToString());
            }
        }

        [Test]
        public void 詳細の文字_名前とデッキタイプと戦い方が出る()
        {
            PieceProfile rook = PieceCatalog.Get(PieceKind.Rook);
            Assert.That(rook.TitleText(), Is.EqualTo("ルーク  アグロ"));
            Assert.That(rook.PlayStyle, Does.StartWith("前半から畳みかける"));
        }

        [Test]
        public void 選択_最初は誰も選んでいず開始できない()
        {
            var state = new PieceSelectState();
            Assert.That(state.Get(PlayerSide.Player1), Is.Null);
            Assert.That(state.Get(PlayerSide.Player2), Is.Null);
            Assert.That(state.IsReady, Is.False);
        }

        [Test]
        public void 選択_片方だけでは開始できず両方選ぶと開始できる()
        {
            var state = new PieceSelectState();
            state.Select(PlayerSide.Player1, PieceKind.Pawn);
            Assert.That(state.IsReady, Is.False);
            state.Select(PlayerSide.Player2, PieceKind.Rook);
            Assert.That(state.IsReady, Is.True);
            Assert.That(state.Get(PlayerSide.Player1), Is.EqualTo(PieceKind.Pawn));
            Assert.That(state.Get(PlayerSide.Player2), Is.EqualTo(PieceKind.Rook));
        }

        [Test]
        public void 選択_同じ駒を両者が選べる()
        {
            var state = new PieceSelectState();
            state.Select(PlayerSide.Player1, PieceKind.Queen);
            state.Select(PlayerSide.Player2, PieceKind.Queen);
            Assert.That(state.IsReady, Is.True);
        }

        [Test]
        public void 選択_選び直すと後の選択に替わる()
        {
            var state = new PieceSelectState();
            state.Select(PlayerSide.Player1, PieceKind.Pawn);
            state.Select(PlayerSide.Player1, PieceKind.King);
            Assert.That(state.Get(PlayerSide.Player1), Is.EqualTo(PieceKind.King));
        }

        [Test]
        public void 選択_消すと誰も選んでいない状態に戻る()
        {
            var state = new PieceSelectState();
            state.Select(PlayerSide.Player1, PieceKind.Pawn);
            state.Select(PlayerSide.Player2, PieceKind.Rook);
            state.Clear();
            Assert.That(state.IsReady, Is.False);
            Assert.That(state.Get(PlayerSide.Player1), Is.Null);
        }

        [Test]
        public void 選択_定義にない駒の種類は断る()
        {
            var state = new PieceSelectState();
            Assert.Throws<ArgumentOutOfRangeException>(() => state.Select(PlayerSide.Player1, (PieceKind)99));
        }

        [Test]
        public void 受け渡し_出した組み合わせを1回だけ受け取れる()
        {
            var handoff = new SelectionHandoff();
            handoff.Submit(PieceKind.Pawn, PieceKind.Bishop);
            Assert.That(handoff.TryConsume(out PieceKind first, out PieceKind second), Is.True);
            Assert.That(first, Is.EqualTo(PieceKind.Pawn));
            Assert.That(second, Is.EqualTo(PieceKind.Bishop));
            Assert.That(handoff.TryConsume(out _, out _), Is.False);
        }

        [Test]
        public void 受け渡し_何も出していなければ受け取れない()
        {
            var handoff = new SelectionHandoff();
            Assert.That(handoff.HasPending, Is.False);
            Assert.That(handoff.TryConsume(out _, out _), Is.False);
        }

        [Test]
        public void 受け渡し_続けて出すと後の組み合わせになる()
        {
            var handoff = new SelectionHandoff();
            handoff.Submit(PieceKind.Pawn, PieceKind.Bishop);
            handoff.Submit(PieceKind.King, PieceKind.King);
            handoff.TryConsume(out PieceKind first, out PieceKind second);
            Assert.That(first, Is.EqualTo(PieceKind.King));
            Assert.That(second, Is.EqualTo(PieceKind.King));
        }
    }
}
