using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Timings;
using NUnit.Framework;
using static Chess.Core.Tests.Cards.LastingEffectMatches;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// #135 で足した移動補助カード (仕様書「カード一覧」の踏み越し段・山の隧道・退却の鐘) の値・行き先の候補・効果のテスト
    /// 候補のマスの出し方と使うときの失敗の扱いは MoveCardTests、#109 で入れたカードは MoveCardCatalogTests で確かめる
    /// </summary>
    public class AddedMoveCardTests
    {
        /// <summary>踏み越し段 (斜め前の左か右へ 1 マス進む)</summary>
        private static Card DewStile => CardCatalog.Get(CardCatalog.PawnDewStile);

        /// <summary>山の隧道 (盤の端から、同じ行か列の反対側の端へ)</summary>
        private static Card MountainTunnel => CardCatalog.Get(CardCatalog.CommonMountainTunnel);

        /// <summary>退却の鐘 (自分から見て一番手前の行の空いているマスへ、そのあと 1 枚引く)</summary>
        private static Card RetreatBell => CardCatalog.Get(CardCatalog.CommonRetreatBell);

        /// <summary>手番の人がカードで行ける候補のマス</summary>
        private static List<BoardPosition> Destinations(Match<Card> match, Card card)
        {
            var results = new List<BoardPosition>();
            match.GetCardDestinations(card, results);
            return results;
        }

        /// <summary>座標の組からマスの一覧を作る</summary>
        private static BoardPosition[] Squares(params (int X, int Y)[] squares)
        {
            return squares.Select(s => new BoardPosition(s.X, s.Y)).ToArray();
        }

        /// <summary>プレイヤーの駒の今のマス</summary>
        private static BoardPosition PositionOf(Match<Card> match, PlayerSide side)
        {
            match.Board.TryGetPosition(match.GetPlayer(side).Piece, out var position);
            return position;
        }

        // ---- 値 ----

        [TestCase(CardCatalog.PawnDewStile, "踏み越し段", 1, DeckType.Pawn)]
        [TestCase(CardCatalog.CommonMountainTunnel, "山の隧道", 2, DeckType.Common)]
        [TestCase(CardCatalog.CommonRetreatBell, "退却の鐘", 2, DeckType.Common)]
        public void 移動補助カードは仕様書の名前とコストとデッキタイプを持ち_行き先を選ぶ(string id, string name, int cost, DeckType deckType)
        {
            var card = CardCatalog.Get(id);

            Assert.That(card, Is.InstanceOf<MoveSupportCard>());
            Assert.That(card.Name, Is.EqualTo(name));
            Assert.That(card.Kind, Is.EqualTo(CardKind.MoveSupport));
            Assert.That(card.Cost, Is.EqualTo(cost));
            Assert.That(card.DeckType, Is.EqualTo(deckType));
            Assert.That(card.UsesDestination, Is.True);
            Assert.That(CardCatalog.Get(id), Is.SameAs(card));
        }

        // ---- 踏み越し段 ----

        [Test]
        public void 踏み越し段の候補は斜め前の左右の1マス_1P()
        {
            var match = Start(PieceKind.Pawn, (3, 3), PieceKind.King, (7, 7), new[] { DewStile }, new Card[0]);

            Assert.That(Destinations(match, DewStile), Is.EquivalentTo(Squares((2, 4), (4, 4))));
        }

        [Test]
        public void 踏み越し段の候補は斜め前の左右の1マス_2Pは盤の下向きが前()
        {
            var match = Start(PieceKind.King, (0, 0), PieceKind.Pawn, (3, 4), new Card[0], new[] { DewStile });
            match.EndTurn(PlayerSide.Player1);

            Assert.That(Destinations(match, DewStile), Is.EquivalentTo(Squares((2, 3), (4, 3))));
        }

        [Test]
        public void 踏み越し段は行き先が空いていなければ選べず_移動しても引かない()
        {
            var match = Start(PieceKind.Pawn, (3, 3), PieceKind.King, (4, 4), new[] { DewStile }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            var hand = player.Hand.Count;
            var cost = player.RemainingCost;

            Assert.That(Destinations(match, DewStile), Is.EquivalentTo(Squares((2, 4))));
            Assert.That(match.TryUseCard(PlayerSide.Player1, DewStile, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryUseCard(PlayerSide.Player1, DewStile, new BoardPosition(2, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, PlayerSide.Player1), Is.EqualTo(new BoardPosition(2, 4)));
            Assert.That(player.Hand.Count, Is.EqualTo(hand - 1));
            // 通常の移動のコストは払わず、カードのコストだけ (ユーザーの判断)
            Assert.That(player.RemainingCost, Is.EqualTo(cost - DewStile.Cost));
        }

        [Test]
        public void 踏み越し段でポーンが斜め前に動くと斜め前に1マス動いた回数が増える()
        {
            var match = Start(PieceKind.Pawn, (3, 1), PieceKind.King, (7, 7), new[] { DewStile }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, DewStile, new BoardPosition(2, 2)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player1).ForwardDiagonalSteps, Is.EqualTo(1));
            Assert.That(match.GetPlayer(PlayerSide.Player2).ForwardDiagonalSteps, Is.EqualTo(0));
        }

        // ---- 山の隧道 ----

        [Test]
        public void 山の隧道は左の端から同じ行の右の端へ行ける()
        {
            var match = Start(PieceKind.King, (0, 3), PieceKind.King, (4, 6), new[] { MountainTunnel }, new Card[0]);

            Assert.That(Destinations(match, MountainTunnel), Is.EquivalentTo(Squares((7, 3))));
        }

        [Test]
        public void 山の隧道は上の端から同じ列の下の端へ行ける()
        {
            var match = Start(PieceKind.King, (2, 7), PieceKind.King, (4, 4), new[] { MountainTunnel }, new Card[0]);

            Assert.That(Destinations(match, MountainTunnel), Is.EquivalentTo(Squares((2, 0))));
        }

        [Test]
        public void 山の隧道は角からは同じ行の反対側の端と同じ列の反対側の端のどちらへも行ける()
        {
            // 角は行の端でも列の端でもあるので、「同じ行か列の反対側の端」の両方が候補になる (仕様書の文の通り)
            var match = Start(PieceKind.King, (0, 0), PieceKind.King, (4, 4), new[] { MountainTunnel }, new Card[0]);

            Assert.That(Destinations(match, MountainTunnel), Is.EquivalentTo(Squares((7, 0), (0, 7))));
        }

        [Test]
        public void 山の隧道は盤の端にいなければ使えない()
        {
            var match = Start(PieceKind.King, (3, 3), PieceKind.King, (4, 6), new[] { MountainTunnel }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            var cost = player.RemainingCost;

            Assert.That(Destinations(match, MountainTunnel), Is.Empty);
            Assert.That(MountainTunnel.CanApply(new CardContext(MountainTunnel, player, match.GetPlayer(PlayerSide.Player2), match.Board)), Is.False);
            Assert.That(match.TryUseCard(PlayerSide.Player1, MountainTunnel, new BoardPosition(7, 3)), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(player.RemainingCost, Is.EqualTo(cost));
        }

        [Test]
        public void 山の隧道は反対側の端のマスに駒がいれば選べない()
        {
            var match = Start(PieceKind.King, (0, 3), PieceKind.King, (7, 3), new[] { MountainTunnel }, new Card[0]);

            Assert.That(Destinations(match, MountainTunnel), Is.Empty);
            Assert.That(match.TryUseCard(PlayerSide.Player1, MountainTunnel, new BoardPosition(7, 3)), Is.EqualTo(MatchActionResult.CannotApply));
        }

        [Test]
        public void 山の隧道は間に駒がいても反対側の端へ移動する()
        {
            // 行き先が空いていることだけが条件なので、間の駒には遮られない (仕様書の文の通り)
            var match = Start(PieceKind.King, (0, 3), PieceKind.King, (4, 3), new[] { MountainTunnel }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, MountainTunnel, new BoardPosition(7, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, PlayerSide.Player1), Is.EqualTo(new BoardPosition(7, 3)));
            Assert.That(PositionOf(match, PlayerSide.Player2), Is.EqualTo(new BoardPosition(4, 3)));
        }

        // ---- 退却の鐘 ----

        [Test]
        public void 退却の鐘の候補は自分から見て一番手前の行の空いているマス_1P()
        {
            var match = Start(PieceKind.King, (3, 4), PieceKind.King, (5, 0), new[] { RetreatBell }, new Card[0]);

            Assert.That(Destinations(match, RetreatBell), Is.EquivalentTo(Squares((0, 0), (1, 0), (2, 0), (3, 0), (4, 0), (6, 0), (7, 0))));
        }

        [Test]
        public void 退却の鐘の候補は自分から見て一番手前の行の空いているマス_2Pは盤の上の行()
        {
            var match = Start(PieceKind.King, (0, 0), PieceKind.King, (3, 4), new Card[0], new[] { RetreatBell });
            match.EndTurn(PlayerSide.Player1);

            Assert.That(Destinations(match, RetreatBell), Is.EquivalentTo(Squares((0, 7), (1, 7), (2, 7), (3, 7), (4, 7), (5, 7), (6, 7), (7, 7))));
        }

        [Test]
        public void 退却の鐘は一番手前の行のマスへ移動したあと1枚引く()
        {
            var match = Start(PieceKind.King, (3, 4), PieceKind.King, (3, 2), new[] { RetreatBell }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            var hand = player.Hand.Count;

            // 間の (3, 2) に駒がいても、行き先が空いていれば移動できる (行き先の条件だけ、仕様書の文の通り)
            Assert.That(match.TryUseCard(PlayerSide.Player1, RetreatBell, new BoardPosition(3, 0)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, PlayerSide.Player1), Is.EqualTo(new BoardPosition(3, 0)));
            // 使った 1 枚が減り、効果で 1 枚引く
            Assert.That(player.Hand.Count, Is.EqualTo(hand));
        }

        [Test]
        public void 退却の鐘は一番手前の行にいるときも同じ行のほかの空いているマスへ移動できる()
        {
            // 仕様書の文は行き先が「一番手前の行の空いているマス」であることだけなので、すでに手前の行にいても使える
            var match = Start(PieceKind.King, (3, 0), PieceKind.King, (3, 7), new[] { RetreatBell }, new Card[0]);

            Assert.That(Destinations(match, RetreatBell), Is.EquivalentTo(Squares((0, 0), (1, 0), (2, 0), (4, 0), (5, 0), (6, 0), (7, 0))));
            Assert.That(match.TryUseCard(PlayerSide.Player1, RetreatBell, new BoardPosition(6, 0)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, PlayerSide.Player1), Is.EqualTo(new BoardPosition(6, 0)));
        }

        [Test]
        public void 退却の鐘は一番手前の行でないマスを選べない()
        {
            var match = Start(PieceKind.King, (3, 4), PieceKind.King, (5, 6), new[] { RetreatBell }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, RetreatBell, new BoardPosition(3, 1)), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(PositionOf(match, PlayerSide.Player1), Is.EqualTo(new BoardPosition(3, 4)));
        }

        // ---- 通りがけの一突き ----

        /// <summary>通りがけの一突き (直前の相手の手番に相手の駒が左右の隣へ来たときだけ、その駒の 1 マス前へ進み 2 ダメージ)</summary>
        private static Card EnPassant => CardCatalog.Get(CardCatalog.PawnEnPassant);

        /// <summary>斜めの抜け道 (斜めに 1 マス移動する) 相手がカードの移動で隣へ来る場面に使う</summary>
        private static Card HiddenPath => CardCatalog.Get(CardCatalog.CommonHiddenPath);

        [Test]
        public void 通りがけの一突きは仕様書の名前とコストとデッキタイプを持ち_行き先を選ぶ()
        {
            var card = EnPassant;

            Assert.That(card, Is.InstanceOf<MoveSupportCard>());
            Assert.That(card.Name, Is.EqualTo("通りがけの一突き"));
            Assert.That(card.Kind, Is.EqualTo(CardKind.MoveSupport));
            Assert.That(card.Cost, Is.EqualTo(1));
            Assert.That(card.DeckType, Is.EqualTo(DeckType.Pawn));
            Assert.That(card.UsesDestination, Is.True);
        }

        [Test]
        public void 通りがけの一突きは相手が通常の移動で左右の隣へ来たら_その駒の1マス前へ進み2ダメージ()
        {
            var match = Start(PieceKind.Pawn, (3, 3), PieceKind.King, (4, 4), new[] { EnPassant }, new Card[0]);
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryMoveTo(PlayerSide.Player2, new BoardPosition(4, 3)), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);
            var player = match.GetPlayer(PlayerSide.Player1);
            var cost = player.RemainingCost;

            // 行き先は左右の隣の相手の駒の、自分から見て 1 マス前 (斜め前) だけ
            Assert.That(Destinations(match, EnPassant), Is.EquivalentTo(Squares((4, 4))));
            Assert.That(match.TryUseCard(PlayerSide.Player1, EnPassant, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, PlayerSide.Player1), Is.EqualTo(new BoardPosition(4, 4)));
            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(GameConfig.Standard.MaxHealth - 2));
            Assert.That(player.RemainingCost, Is.EqualTo(cost - EnPassant.Cost));
            // 斜め前に 1 マス動いた回数に数える (仕様書のカードの文、#120)
            Assert.That(player.ForwardDiagonalSteps, Is.EqualTo(1));
        }

        [Test]
        public void 通りがけの一突きは相手がカードの移動で左右の隣へ来たときも使える()
        {
            // 通常の移動もカードの移動も「移動してきた」に数える (ユーザーの判断、docs/decisions/0037)
            var match = Start(PieceKind.Pawn, (3, 3), PieceKind.King, (1, 4), new[] { EnPassant }, new[] { HiddenPath });
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player2, HiddenPath, new BoardPosition(2, 3)), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(Destinations(match, EnPassant), Is.EquivalentTo(Squares((2, 4))));
        }

        [Test]
        public void 通りがけの一突きは2Pでも自分から見て1マス前へ進む()
        {
            var match = Start(PieceKind.King, (2, 5), PieceKind.Pawn, (4, 4), new Card[0], new[] { EnPassant });
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player1);

            // 2P の前方は盤の下向き
            Assert.That(Destinations(match, EnPassant), Is.EquivalentTo(Squares((3, 3))));
            Assert.That(match.TryUseCard(PlayerSide.Player2, EnPassant, new BoardPosition(3, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current, Is.EqualTo(GameConfig.Standard.MaxHealth - 2));
            Assert.That(match.GetPlayer(PlayerSide.Player2).ForwardDiagonalSteps, Is.EqualTo(1));
        }

        [Test]
        public void 通りがけの一突きはもとから左右の隣にいた相手の駒には使えない()
        {
            var match = Start(PieceKind.Pawn, (3, 3), PieceKind.King, (4, 3), new[] { EnPassant }, new Card[0]);
            SkipRound(match);
            var cost = match.GetPlayer(PlayerSide.Player1).RemainingCost;

            // 候補のマスは形だけで出し、使えるかは条件の部品で決まる (1 回の手番に 1 枚だけのカードと同じ、Match.CheckUseCard で見分ける)
            Assert.That(match.CheckUseCard(PlayerSide.Player1, EnPassant), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryUseCard(PlayerSide.Player1, EnPassant, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(cost));
        }

        [Test]
        public void 通りがけの一突きは相手の最後の移動が隣で終わっていなければ_自分が動いて隣になっても使えない()
        {
            // 判定は相手がその手番に最後に終えた移動 (ユーザーの判断、docs/decisions/0037)
            var match = Start(PieceKind.Pawn, (3, 3), PieceKind.King, (4, 4), new[] { EnPassant }, new Card[0]);
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryMoveTo(PlayerSide.Player2, new BoardPosition(4, 3)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player2).LastMoveEndedBesideOpponent, Is.True);
            Assert.That(match.TryMoveTo(PlayerSide.Player2, new BoardPosition(5, 2)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.GetPlayer(PlayerSide.Player2).LastMoveEndedBesideOpponent, Is.False);
            match.EndTurn(PlayerSide.Player2);
            // ポーンは後ろと左右にも 1 マス動ける (特殊能力) 相手の駒 (5, 2) の左の隣へ行く
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 2)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(4, 2)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.CheckUseCard(PlayerSide.Player1, EnPassant), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryUseCard(PlayerSide.Player1, EnPassant, new BoardPosition(5, 3)), Is.EqualTo(MatchActionResult.CannotApply));
        }

        [Test]
        public void 通りがけの一突きは使うときに相手の駒が左右の隣にいなければ使えない()
        {
            var match = Start(PieceKind.Pawn, (3, 3), PieceKind.King, (4, 4), new[] { EnPassant }, new Card[0]);
            match.EndTurn(PlayerSide.Player1);
            match.TryMoveTo(PlayerSide.Player2, new BoardPosition(4, 3));
            match.EndTurn(PlayerSide.Player2);
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(Destinations(match, EnPassant), Is.Empty);
        }

        [Test]
        public void 通りがけの一突きは相手の駒の1マス前が盤の外なら使えない()
        {
            var match = Start(PieceKind.Pawn, (3, 7), PieceKind.King, (5, 6), new[] { EnPassant }, new Card[0]);
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryMoveTo(PlayerSide.Player2, new BoardPosition(4, 7)), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(Destinations(match, EnPassant), Is.Empty);
        }

        [Test]
        public void 入れ替えの仮面で左右の隣になっても通りがけの一突きは使えない()
        {
            // 入れ替えは移動ではないので、最後の移動の記録を書かない (docs/decisions/0028)
            var masks = CardCatalog.Get(CardCatalog.QueenMasks);
            var match = Start(PieceKind.Pawn, (3, 3), PieceKind.Queen, (4, 3), new[] { EnPassant }, new[] { masks });
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player2, masks), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(PositionOf(match, PlayerSide.Player2), Is.EqualTo(new BoardPosition(3, 3)));
            Assert.That(match.CheckUseCard(PlayerSide.Player1, EnPassant), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryUseCard(PlayerSide.Player1, EnPassant, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.CannotApply));
        }

        [Test]
        public void 通りがけの一突きのダメージは攻撃カードのダメージでないので次の攻撃の加算は効かず残る()
        {
            var ballista = CardCatalog.Get(CardCatalog.RookBallista);
            var match = Start(PieceKind.Pawn, (3, 3), PieceKind.King, (4, 4), new[] { ballista, EnPassant }, new Card[0]);
            match.EndTurn(PlayerSide.Player1);
            match.TryMoveTo(PlayerSide.Player2, new BoardPosition(4, 3));
            match.EndTurn(PlayerSide.Player2);
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, ballista), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, EnPassant, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(GameConfig.Standard.MaxHealth - 2));
            Assert.That(player.LastingEffects.AttackDamageBonus, Is.EqualTo(2));
        }

        [Test]
        public void 通りがけの一突きのダメージには祝福の鐘の減少が効く()
        {
            var bell = CardCatalog.Get(CardCatalog.BishopBellTower);
            var match = Start(PieceKind.Pawn, (3, 3), PieceKind.King, (4, 4), new[] { EnPassant }, new[] { bell });
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player2, bell), Is.EqualTo(MatchActionResult.Success));
            match.TryMoveTo(PlayerSide.Player2, new BoardPosition(4, 3));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, EnPassant, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(GameConfig.Standard.MaxHealth - 1));
        }

        [Test]
        public void 最後の移動が隣で終わったかの欄は自分の手番の始めに戻る()
        {
            var match = Start(PieceKind.Pawn, (3, 3), PieceKind.King, (4, 4), new Card[0], new Card[0]);
            match.EndTurn(PlayerSide.Player1);
            match.TryMoveTo(PlayerSide.Player2, new BoardPosition(4, 3));
            var opponent = match.GetPlayer(PlayerSide.Player2);

            Assert.That(opponent.LastMoveEndedBesideOpponent, Is.True);
            match.EndTurn(PlayerSide.Player2);
            // 相手の手番のあいだは残り、直前の手番の値として読める (docs/decisions/0032 の形)
            Assert.That(opponent.LastMoveEndedBesideOpponent, Is.True);
            match.EndTurn(PlayerSide.Player1);

            Assert.That(opponent.LastMoveEndedBesideOpponent, Is.False);
        }

        // ---- 霧の退き ----

        /// <summary>霧の退き (相手の駒から離れる向きへ 8 方向に 2 マスまで、そのあと相手の次の手番のドローのコスト +1)</summary>
        private static Card MistRetreat => CardCatalog.Get(CardCatalog.QueenMistRetreat);

        [Test]
        public void 霧の退きは仕様書の名前とコストとデッキタイプを持ち_行き先を選ぶ()
        {
            var card = MistRetreat;

            Assert.That(card, Is.InstanceOf<MoveSupportCard>());
            Assert.That(card.Name, Is.EqualTo("霧の退き"));
            Assert.That(card.Kind, Is.EqualTo(CardKind.MoveSupport));
            Assert.That(card.Cost, Is.EqualTo(2));
            Assert.That(card.DeckType, Is.EqualTo(DeckType.Queen));
            Assert.That(card.UsesDestination, Is.True);
        }

        [Test]
        public void 霧の退きの候補は相手から自分への向きとの角度が90度より小さい向きへ2マスまで_相手が真下()
        {
            // 離れる向きは、相手から自分への向きとの内積が正の向き (ユーザーの判断、docs/decisions/0037)
            var match = Start(PieceKind.Queen, (3, 4), PieceKind.King, (3, 1), new[] { MistRetreat }, new Card[0]);

            Assert.That(Destinations(match, MistRetreat), Is.EquivalentTo(Squares((3, 5), (3, 6), (2, 5), (1, 6), (4, 5), (5, 6))));
        }

        [Test]
        public void 霧の退きの候補は相手が斜めにいれば離れる側の3方向()
        {
            var match = Start(PieceKind.Queen, (3, 4), PieceKind.King, (1, 2), new[] { MistRetreat }, new Card[0]);

            // 左上と右下は相手から自分への向きと直角なので入らない
            Assert.That(Destinations(match, MistRetreat), Is.EquivalentTo(Squares((4, 4), (5, 4), (3, 5), (3, 6), (4, 5), (5, 6))));
        }

        [Test]
        public void 霧の退きの候補は相手が横に少しずれていれば4方向()
        {
            // 相手から自分への向き (3, 1): 右・上・右上・右下が正、左上は -3+1 で負
            var match = Start(PieceKind.Queen, (3, 4), PieceKind.King, (0, 3), new[] { MistRetreat }, new Card[0]);

            Assert.That(Destinations(match, MistRetreat), Is.EquivalentTo(Squares(
                (4, 4), (5, 4), (3, 5), (3, 6), (4, 5), (5, 6), (4, 3), (5, 2))));
        }

        [Test]
        public void 霧の退きは盤の端の手前まで_2Pも同じ決まり()
        {
            var match = Start(PieceKind.King, (3, 6), PieceKind.Queen, (3, 1), new Card[0], new[] { MistRetreat });
            match.EndTurn(PlayerSide.Player1);

            Assert.That(Destinations(match, MistRetreat), Is.EquivalentTo(Squares((3, 0), (2, 0), (4, 0))));
        }

        [Test]
        public void 霧の退きは離れる向きに進めなければ使えず_近づく向きは選べない()
        {
            var match = Start(PieceKind.Queen, (3, 7), PieceKind.King, (3, 1), new[] { MistRetreat }, new Card[0]);

            Assert.That(Destinations(match, MistRetreat), Is.Empty);
            Assert.That(match.TryUseCard(PlayerSide.Player1, MistRetreat, new BoardPosition(3, 6)), Is.EqualTo(MatchActionResult.CannotApply));
        }

        [Test]
        public void 霧の退きは移動したあと相手の次の手番のドローのコストを1増やす()
        {
            var match = Start(PieceKind.Queen, (3, 4), PieceKind.King, (3, 1), new[] { MistRetreat }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, MistRetreat, new BoardPosition(3, 6)), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player1);

            Assert.That(PositionOf(match, PlayerSide.Player1), Is.EqualTo(new BoardPosition(3, 6)));
            Assert.That(match.GetPlayer(PlayerSide.Player2).NextDrawCost, Is.EqualTo(2));
            Assert.That(match.GetPlayer(PlayerSide.Player1).LastingEffects.DrawCostIncrease, Is.EqualTo(0));
        }

        [Test]
        public void 霧の退きのドローのコストの加算は霧の帳とも霧の退きどうしとも重なる()
        {
            // DrawCostIncrease は #135 で重なる効果にした (ユーザーの判断、docs/decisions/0037)
            var veil = CardCatalog.Get(CardCatalog.QueenFogVeil);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (3, 0), new[] { veil, MistRetreat, MistRetreat }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, MistRetreat, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, MistRetreat, new BoardPosition(3, 5)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, veil), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.DrawCostIncrease, Is.EqualTo(3));
            Assert.That(match.GetPlayer(PlayerSide.Player2).NextDrawCost, Is.EqualTo(4));
        }

        // ---- 追い風 ----

        /// <summary>追い風 (この手番、通常の移動にだけ使えるコストを 2 得る)</summary>
        private static Card Tailwind => CardCatalog.Get(CardCatalog.CommonTailwind);

        /// <summary>1 ターンに使えるコストを決めて、1P が先攻の試合を始める ほかは LastingEffectMatches.Start と同じ</summary>
        private static Match<Card> StartWithCost(int turnCost, PieceKind kind1, (int X, int Y) p1, PieceKind kind2, (int X, int Y) p2,
            IEnumerable<Card> deck1, IEnumerable<Card> deck2)
        {
            var board = new GameBoard(GameConfig.Standard);
            var piece1 = new Piece(kind1, PlayerSide.Player1, GameConfig.Standard);
            var piece2 = new Piece(kind2, PlayerSide.Player2, GameConfig.Standard);
            board.Place(piece1, new BoardPosition(p1.X, p1.Y));
            board.Place(piece2, new BoardPosition(p2.X, p2.Y));
            var match = new Match<Card>(GameConfig.Standard, board, piece1, piece2,
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10).Concat(deck1), new CardEffectTests.NoShuffleRandom()),
                new DeckPile<Card>(Enumerable.Repeat(CardEffectTests.Filler, 10).Concat(deck2), new CardEffectTests.NoShuffleRandom()),
                new Chess.Core.Turns.FixedCostSupply(turnCost), PlayerSide.Player1, new TimingRule[0]);
            match.Start();
            return match;
        }

        [Test]
        public void 追い風は仕様書の名前とコストとデッキタイプを持ち_行き先を選ばずに使う()
        {
            var card = Tailwind;

            Assert.That(card, Is.InstanceOf<MoveSupportCard>());
            Assert.That(card.Name, Is.EqualTo("追い風"));
            Assert.That(card.Kind, Is.EqualTo(CardKind.MoveSupport));
            Assert.That(card.Cost, Is.EqualTo(1));
            Assert.That(card.DeckType, Is.EqualTo(DeckType.Common));
            Assert.That(card.UsesDestination, Is.False);
        }

        [Test]
        public void 追い風を使うと通常の移動にだけ使えるコストを2得る()
        {
            var match = Start(PieceKind.King, (3, 3), PieceKind.King, (3, 6), new[] { Tailwind }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, Tailwind), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.MoveOnlyCost, Is.EqualTo(2));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 1));
        }

        [Test]
        public void 通常の移動は先に追い風の分から払い_足りない分を共用のコストから払う()
        {
            var match = Start(PieceKind.Rook, (0, 0), PieceKind.King, (7, 7), new[] { Tailwind }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, Tailwind);

            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(0, 1)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.MoveOnlyCost, Is.EqualTo(1));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 1));

            // 3 マスで 3 のうち、追い風の残り 1 を先に使い、2 を共用から払う
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 1)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.MoveOnlyCost, Is.EqualTo(0));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 1 - 2));
        }

        [Test]
        public void 追い風の分はドローとカードには使えないが通常の移動には使える()
        {
            var match = StartWithCost(1, PieceKind.King, (3, 3), PieceKind.King, (3, 6), new[] { HiddenPath, Tailwind }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, Tailwind);
            Assert.That(player.RemainingCost, Is.EqualTo(0));

            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.NotEnoughCost));
            Assert.That(match.TryUseCard(PlayerSide.Player1, HiddenPath, new BoardPosition(4, 4)), Is.EqualTo(MatchActionResult.NotEnoughCost));
            var movable = new List<BoardPosition>();
            match.GetMovablePositions(movable);
            Assert.That(movable, Has.Count.EqualTo(8));
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(2, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(2, 3)), Is.EqualTo(MatchActionResult.NotEnoughCost));
            match.GetMovablePositions(movable);
            Assert.That(movable, Is.Empty);
        }

        [Test]
        public void 追い風の分は手番の終わりに消え_ナイトの持ち越しにも入らない()
        {
            var match = StartWithCost(1, PieceKind.Knight, (3, 3), PieceKind.King, (7, 7), new[] { Tailwind }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, Tailwind);

            match.EndTurn(PlayerSide.Player1);
            Assert.That(player.MoveOnlyCost, Is.EqualTo(0));
            match.EndTurn(PlayerSide.Player2);

            // 共用の残りは 0 だったので持ち越しはなく、追い風の 2 も持ち越さない
            Assert.That(player.RemainingCost, Is.EqualTo(1));
            Assert.That(player.MoveOnlyCost, Is.EqualTo(0));
        }

        [Test]
        public void 追い風の分で払った移動は移動で使ったコストに数えず_カードとドローにも入らない()
        {
            // 足音の代償・浪費の報いの数え方 (ユーザーの判断、docs/decisions/0037)
            var match = Start(PieceKind.Rook, (0, 0), PieceKind.King, (7, 7), new[] { Tailwind }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, Tailwind);

            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(0, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.NormalMovesThisTurn, Is.EqualTo(1));
            Assert.That(player.MoveCostThisTurn, Is.EqualTo(1));
            Assert.That(player.CostPaidThisTurn, Is.EqualTo(Tailwind.Cost + 1));
            Assert.That(player.CardAndDrawCostThisTurn, Is.EqualTo(Tailwind.Cost));
        }

        [Test]
        public void 鉛の足枷で重くなった移動のコストも追い風の分から払える()
        {
            var shackle = CardCatalog.Get(CardCatalog.QueenLeadShackle);
            var match = Start(PieceKind.King, (3, 3), PieceKind.Queen, (7, 7), new[] { Tailwind }, new[] { shackle });
            match.EndTurn(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player2, shackle);
            match.EndTurn(PlayerSide.Player2);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, Tailwind);

            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.MoveOnlyCost, Is.EqualTo(0));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 1));
        }

        [Test]
        public void 通常の移動で払える量は共用の残りと追い風の分の合計()
        {
            // 画面が移動モードの払えるかを見るときに読む (docs/decisions/0037)
            var match = Start(PieceKind.King, (3, 3), PieceKind.King, (3, 6), new[] { Tailwind }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            Assert.That(player.AvailableMoveCost, Is.EqualTo(TurnCost));

            match.TryUseCard(PlayerSide.Player1, Tailwind);

            Assert.That(player.AvailableMoveCost, Is.EqualTo(TurnCost - 1 + 2));
        }

        [Test]
        public void 毒の薔薇で重くなった移動のコストも追い風の分から払える()
        {
            // ユーザーの判断 (2026-12-31、docs/decisions/0037) 鉛の足枷と同じ
            var rose = CardCatalog.Get(CardCatalog.QueenPoisonRose);
            var match = Start(PieceKind.King, (3, 3), PieceKind.Queen, (3, 6), new[] { Tailwind }, new[] { rose });
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player2, rose, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);
            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(3, 4)), Is.EqualTo(MatchActionResult.Success));
            // 毒の薔薇は止まった人のその次の手番に効く (#134)
            SkipRound(match);
            var player = match.GetPlayer(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player1, Tailwind);

            Assert.That(match.TryMoveTo(PlayerSide.Player1, new BoardPosition(2, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.MoveOnlyCost, Is.EqualTo(0));
            Assert.That(player.RemainingCost, Is.EqualTo(TurnCost - 1));
        }

        [Test]
        public void 女王の扇で相手の駒を自分の駒の隣へ押しても_どちらの最後の移動の欄も変わらず通りがけの一突きは使えない()
        {
            // 動かした人と駒の持ち主が違う移動は、どちらの手番の移動でもないので書かない (BesideOpponentMoveRule)
            var fan = CardCatalog.Get(CardCatalog.QueenFan);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.Pawn, (4, 4), new[] { fan }, new[] { EnPassant });

            Assert.That(match.TryUseCard(PlayerSide.Player1, fan, new BoardPosition(4, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, PlayerSide.Player2), Is.EqualTo(new BoardPosition(4, 3)));
            Assert.That(match.GetPlayer(PlayerSide.Player1).LastMoveEndedBesideOpponent, Is.False);
            Assert.That(match.GetPlayer(PlayerSide.Player2).LastMoveEndedBesideOpponent, Is.False);
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.CheckUseCard(PlayerSide.Player2, EnPassant), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryUseCard(PlayerSide.Player2, EnPassant, new BoardPosition(3, 2)), Is.EqualTo(MatchActionResult.CannotApply));
        }

        [Test]
        public void 霧の退きの形は離れる向きの途中に駒があればその手前で止まる()
        {
            // 駒を 3 つ置き、形をじかに呼ぶ 相手の駒は真下、自分の駒の真上に別の駒がある
            var board = new GameBoard(GameConfig.Standard);
            var mine = new Piece(PieceKind.Queen, PlayerSide.Player1, GameConfig.Standard);
            var opponent = new Piece(PieceKind.King, PlayerSide.Player2, GameConfig.Standard);
            var blocker = new Piece(PieceKind.Pawn, PlayerSide.Player1, GameConfig.Standard);
            board.Place(mine, new BoardPosition(3, 3));
            board.Place(opponent, new BoardPosition(3, 0));
            board.Place(blocker, new BoardPosition(4, 5));
            var results = new List<BoardPosition>();

            MoveShapes.AwayLine(2).GetDestinations(board, mine, results);

            // (4, 5) は離れる向きのどの線の上にもないので、上・左上・右上へ 2 マスずつ進める
            Assert.That(results, Is.EquivalentTo(Squares((3, 4), (3, 5), (2, 4), (1, 5), (4, 4), (5, 5))));

            board.TryMoveTo(blocker, new BoardPosition(3, 4));
            MoveShapes.AwayLine(2).GetDestinations(board, mine, results);

            // 真上の (3, 4) に駒があるので、上へは 1 マスも進めない
            Assert.That(results, Is.EquivalentTo(Squares((2, 4), (1, 5), (4, 4), (5, 5))));

            board.TryMoveTo(blocker, new BoardPosition(2, 4));
            MoveShapes.AwayLine(2).GetDestinations(board, mine, results);

            // 左上の 1 マス目 (2, 4) に駒があるので、その先の (1, 5) は空いていても行けない
            Assert.That(results, Is.EquivalentTo(Squares((3, 4), (3, 5), (4, 4), (5, 5))));
        }

        [Test]
        public void 退却の鐘は手札が上限の5枚でも先に捨て札に置くので1枚引ける()
        {
            // 使ったカードは払って捨て札に置いてから効果を与える (仕様書「カードを使うとき」の例と同じ)
            var match = Start(PieceKind.King, (3, 4), PieceKind.King, (5, 6), new[] { RetreatBell }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.HandCount, Is.EqualTo(player.HandLimit));
            var deck = player.DeckCount;

            Assert.That(match.TryUseCard(PlayerSide.Player1, RetreatBell, new BoardPosition(3, 0)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.HandCount, Is.EqualTo(player.HandLimit));
            Assert.That(player.DeckCount, Is.EqualTo(deck - 1));
        }

        [Test]
        public void 山の隧道で止まったマスに相手の罠があれば発動する()
        {
            // 移動補助カードの移動も、止まったマスで罠が発動する (#134、docs/decisions/0033)
            var caltrops = CardCatalog.Get(CardCatalog.CommonCaltrops);
            var match = Start(PieceKind.King, (0, 3), PieceKind.King, (6, 3), new[] { MountainTunnel }, new[] { caltrops });
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player2, caltrops), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, MountainTunnel, new BoardPosition(7, 3)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(PositionOf(match, PlayerSide.Player1), Is.EqualTo(new BoardPosition(7, 3)));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current, Is.EqualTo(GameConfig.Standard.MaxHealth - 2));
        }
    }
}
