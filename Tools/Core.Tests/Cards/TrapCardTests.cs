using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Moves;
using Chess.Core.Pieces;
using Chess.Core.Placements;
using NUnit.Framework;
using static Chess.Core.Tests.Cards.LastingEffectMatches;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// 罠のカード 5 枚と、相手の駒を動かす女王の扇 (仕様書「カード一覧」「罠」) の値と効果のテスト (#134、docs/decisions/0033)
    /// 盤に置いたものは、見る人を付けた問い合わせ (Match.GetPlacedObjects) で読む
    /// </summary>
    public class TrapCardTests
    {
        /// <summary>体力の最大 (20)</summary>
        private static readonly int Max = LastingEffectMatches.Config.MaxHealth;

        /// <summary>カタログのカード</summary>
        private static Card Get(string id) => CardCatalog.Get(id);

        /// <summary>マス</summary>
        private static BoardPosition At(int x, int y) => new BoardPosition(x, y);

        /// <summary>見る人に見える、盤に置かれたものの一覧</summary>
        private static List<PlacedObjectView> Visible(Match<Card> match, PlayerSide viewer)
        {
            var results = new List<PlacedObjectView>();
            match.GetPlacedObjects(viewer, results);
            return results;
        }

        /// <summary>カードの行き先の候補</summary>
        private static List<BoardPosition> Destinations(Match<Card> match, Card card)
        {
            var results = new List<BoardPosition>();
            match.GetCardDestinations(card, results);
            return results;
        }

        /// <summary>手番の人の駒の、行き先ごとの通常の移動のコスト</summary>
        private static int MoveCost(Match<Card> match, BoardPosition destination)
        {
            var options = new List<MoveOption>();
            match.GetMoveOptions(options);
            return options.Single(o => o.Destination == destination).Cost;
        }

        // ---- 値 ----

        [TestCase(CardCatalog.CommonSnare, "くくり罠", CardKind.Special, 1, DeckType.Common, true)]
        [TestCase(CardCatalog.KnightPitfall, "落とし穴", CardKind.Special, 2, DeckType.Knight, true)]
        [TestCase(CardCatalog.QueenPoisonRose, "毒の薔薇", CardKind.Special, 2, DeckType.Queen, true)]
        [TestCase(CardCatalog.CommonCaltrops, "四方の鉄菱", CardKind.Special, 2, DeckType.Common, false)]
        [TestCase(CardCatalog.CommonLantern, "角灯", CardKind.Special, 1, DeckType.Common, false)]
        [TestCase(CardCatalog.QueenFan, "女王の扇", CardKind.Special, 2, DeckType.Queen, true)]
        public void 仕様書の名前と種類とコストとデッキタイプを持つ(string id, string name, CardKind kind, int cost, DeckType deckType, bool usesDestination)
        {
            var card = Get(id);

            Assert.That(card.Name, Is.EqualTo(name));
            Assert.That(card.Kind, Is.EqualTo(kind));
            Assert.That(card.Cost, Is.EqualTo(cost));
            Assert.That(card.DeckType, Is.EqualTo(deckType));
            Assert.That(card.UsesDestination, Is.EqualTo(usesDestination));
            Assert.That(CardCatalog.Get(id), Is.SameAs(card));
        }

        // ---- 置くマスと見え方 ----

        [Test]
        public void くくり罠は盤の空きマスのどこにでも置ける()
        {
            var snare = Get(CardCatalog.CommonSnare);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (7, 7), new[] { snare }, new Card[0]);

            var destinations = Destinations(match, snare);

            Assert.That(destinations, Has.Count.EqualTo(62));
            Assert.That(destinations, Does.Not.Contain(At(0, 0)));
            Assert.That(destinations, Does.Not.Contain(At(7, 7)));
        }

        [Test]
        public void 相手に見えない罠は置いた人だけに見える()
        {
            var snare = Get(CardCatalog.CommonSnare);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (4, 6), new[] { snare }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, snare, At(4, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(Visible(match, PlayerSide.Player1), Is.EqualTo(new[]
            {
                new PlacedObjectView(PlacedObjectKind.Snare, PlayerSide.Player1, At(4, 5), false),
            }));
            Assert.That(Visible(match, PlayerSide.Player2), Is.Empty);
        }

        [Test]
        public void 相手の見えない罠のマスにも置けて_自分の罠と相手から見える罠のマスには置けない()
        {
            // 候補から相手の見えない罠の場所がわからないようにする (ユーザーの判断、#134)
            var snare = Get(CardCatalog.CommonSnare);
            var caltrops = Get(CardCatalog.CommonCaltrops);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (4, 6), new[] { caltrops, snare }, new[] { snare });

            match.TryUseCard(PlayerSide.Player1, snare, At(4, 5));
            // 鉄菱は (1, 0) と (0, 1) に置かれ、相手から見える
            match.TryUseCard(PlayerSide.Player1, caltrops);
            Assert.That(Destinations(match, snare), Does.Not.Contain(At(4, 5)));
            match.EndTurn(PlayerSide.Player1);

            var destinations = Destinations(match, snare);

            Assert.That(destinations, Does.Contain(At(4, 5)));
            Assert.That(destinations, Does.Not.Contain(At(1, 0)));
            Assert.That(destinations, Does.Not.Contain(At(0, 1)));
        }

        [Test]
        public void 両者の罠が重なったマスに止まった駒には相手の罠だけが効く()
        {
            var snare = Get(CardCatalog.CommonSnare);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (4, 6), new[] { snare }, new[] { snare });
            match.TryUseCard(PlayerSide.Player1, snare, At(4, 5));
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player2, snare, At(4, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.TryMoveTo(PlayerSide.Player2, At(4, 5)), Is.EqualTo(MatchActionResult.Success));

            // 1P のくくり罠は発動して消え、2P のくくり罠は残る
            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.MoveLock, Is.EqualTo(1));
            Assert.That(Visible(match, PlayerSide.Player1), Is.Empty);
            Assert.That(Visible(match, PlayerSide.Player2), Is.EqualTo(new[]
            {
                new PlacedObjectView(PlacedObjectKind.Snare, PlayerSide.Player2, At(4, 5), false),
            }));
        }

        [Test]
        public void 置ける数を超えると一番古いものを消して置き直す()
        {
            // くくり罠は 1 つまで、毒の薔薇は 2 つまで 数えるのはそのカードの罠で、持ち主ごとに盤に残っている数 (ユーザーの判断、#134)
            var snare = Get(CardCatalog.CommonSnare);
            var rose = Get(CardCatalog.QueenPoisonRose);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (0, 7), new[] { rose, rose, rose }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, rose, At(3, 4));
            match.TryUseCard(PlayerSide.Player1, rose, At(3, 5));
            match.TryUseCard(PlayerSide.Player1, rose, At(3, 6));

            Assert.That(Visible(match, PlayerSide.Player1).Select(v => v.Position), Is.EqualTo(new[] { At(3, 5), At(3, 6) }));

            var match2 = Start(PieceKind.Queen, (3, 3), PieceKind.King, (0, 7), new[] { snare, snare }, new Card[0]);
            match2.TryUseCard(PlayerSide.Player1, snare, At(2, 2));
            match2.TryUseCard(PlayerSide.Player1, snare, At(5, 5));

            Assert.That(Visible(match2, PlayerSide.Player1).Select(v => v.Position), Is.EqualTo(new[] { At(5, 5) }));
        }

        // ---- 発動の決まり ----

        [Test]
        public void くくり罠に止まった相手の駒はその手番それ以上自分で動けず_次の手番には動ける()
        {
            var snare = Get(CardCatalog.CommonSnare);
            var ferry = Get(CardCatalog.CommonFerry);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (4, 6), new[] { snare }, new[] { ferry });
            match.TryUseCard(PlayerSide.Player1, snare, At(4, 5));
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.TryMoveTo(PlayerSide.Player2, At(4, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(Visible(match, PlayerSide.Player1), Is.Empty);
            Assert.That(match.TryMoveTo(PlayerSide.Player2, At(4, 4)), Is.EqualTo(MatchActionResult.CannotMove));
            var movable = new List<BoardPosition>();
            match.GetMovablePositions(movable);
            Assert.That(movable, Is.Empty);
            // 移動補助カードの移動も止める
            Assert.That(match.TryUseCard(PlayerSide.Player2, ferry, At(4, 3)), Is.EqualTo(MatchActionResult.CannotApply));

            SkipRound(match);

            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.MoveLock, Is.EqualTo(0));
            Assert.That(match.TryMoveTo(PlayerSide.Player2, At(4, 4)), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 罠のマスを通り過ぎても発動しない()
        {
            var snare = Get(CardCatalog.CommonSnare);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.Rook, (4, 7), new[] { snare }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, snare, At(4, 5));
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.TryMoveTo(PlayerSide.Player2, At(4, 4)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(Visible(match, PlayerSide.Player1), Has.Count.EqualTo(1));
            Assert.That(match.TryMoveTo(PlayerSide.Player2, At(4, 3)), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 罠のマスを飛び越えても発動しない()
        {
            var snare = Get(CardCatalog.CommonSnare);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.Knight, (4, 7), new[] { snare }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, snare, At(4, 6));
            match.EndTurn(PlayerSide.Player1);

            // (4, 7) から (3, 5) への L 字は (4, 6) の上を越える
            Assert.That(match.TryMoveTo(PlayerSide.Player2, At(3, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(Visible(match, PlayerSide.Player1), Has.Count.EqualTo(1));
            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.MoveLock, Is.EqualTo(0));
        }

        [Test]
        public void 自分の駒が自分の罠に止まっても発動せず罠は残る()
        {
            var snare = Get(CardCatalog.CommonSnare);
            var match = Start(PieceKind.Queen, (4, 4), PieceKind.King, (7, 7), new[] { snare }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, snare, At(4, 5));

            Assert.That(match.TryMoveTo(PlayerSide.Player1, At(4, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(Visible(match, PlayerSide.Player1), Has.Count.EqualTo(1));
            Assert.That(match.TryMoveTo(PlayerSide.Player1, At(4, 6)), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 罠のダメージは祝福の鐘で減り_大弩の巻き上げでは増えない()
        {
            // 罠のダメージは持ち主が与えるダメージとしてタイミングを通る 罠は攻撃カードではない (#134)
            var pitfall = Get(CardCatalog.KnightPitfall);
            var bell = Get(CardCatalog.BishopBellTower);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (4, 7), new[] { pitfall }, new[] { bell });
            match.TryUseCard(PlayerSide.Player1, pitfall, At(4, 5));
            match.EndTurn(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player2, bell);
            match.TryMoveTo(PlayerSide.Player2, At(4, 6));

            match.TryMoveTo(PlayerSide.Player2, At(4, 5));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 2));

            var rose = Get(CardCatalog.QueenPoisonRose);
            var fan = Get(CardCatalog.QueenFan);
            var ballista = Get(CardCatalog.RookBallista);
            var match2 = Start(PieceKind.Queen, (3, 3), PieceKind.King, (5, 6), new[] { rose, fan, ballista }, new Card[0]);
            match2.TryUseCard(PlayerSide.Player1, ballista);
            match2.TryUseCard(PlayerSide.Player1, rose, At(5, 5));

            match2.TryUseCard(PlayerSide.Player1, fan, At(5, 5));

            Assert.That(match2.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 3));
            Assert.That(match2.GetPlayer(PlayerSide.Player1).LastingEffects.AttackDamageBonus, Is.EqualTo(2));
        }

        [Test]
        public void 移動補助カードの移動で落とし穴に止まっても発動して3ダメージ()
        {
            var pitfall = Get(CardCatalog.KnightPitfall);
            var ferry = Get(CardCatalog.CommonFerry);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (4, 7), new[] { pitfall }, new[] { ferry });
            match.TryUseCard(PlayerSide.Player1, pitfall, At(4, 5));
            match.EndTurn(PlayerSide.Player1);

            // 渡し舟は 2 マス先へ跳ぶ
            Assert.That(match.TryUseCard(PlayerSide.Player2, ferry, At(4, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 3));
            Assert.That(Visible(match, PlayerSide.Player1), Is.Empty);
        }

        [Test]
        public void 千鳥足の行軍の1回目でくくり罠に止まると2回目には進めない()
        {
            // 1 回目のマスも「止まった」とみなす (ユーザーの判断、#134)
            var snare = Get(CardCatalog.CommonSnare);
            var zigzag = Get(CardCatalog.PawnZigzagMarch);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.Pawn, (3, 6), new[] { snare }, new[] { zigzag });
            match.TryUseCard(PlayerSide.Player1, snare, At(4, 5));
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player2, zigzag, At(4, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.MoveLock, Is.EqualTo(1));
            Assert.That(match.HasFollowUpMove, Is.False);
            Assert.That(match.TryFollowUpMove(PlayerSide.Player2, At(5, 4)), Is.EqualTo(MatchActionResult.NoFollowUpMove));
        }

        [Test]
        public void 千鳥足の行軍の1回目で落とし穴に止まるとダメージを受け_2回目は選べる()
        {
            var pitfall = Get(CardCatalog.KnightPitfall);
            var zigzag = Get(CardCatalog.PawnZigzagMarch);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.Pawn, (3, 6), new[] { pitfall }, new[] { zigzag });
            match.TryUseCard(PlayerSide.Player1, pitfall, At(4, 5));
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player2, zigzag, At(4, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 3));
            Assert.That(match.HasFollowUpMove, Is.True);
            Assert.That(match.TryFollowUpMove(PlayerSide.Player2, At(5, 4)), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 入れ替えの仮面で相手の罠のマスへ入れ替わっても発動しない()
        {
            // 入れ替えは移動ではない (docs/decisions/0028)
            var snare = Get(CardCatalog.CommonSnare);
            var masks = Get(CardCatalog.QueenMasks);
            var match = Start(PieceKind.Queen, (4, 4), PieceKind.King, (7, 7), new[] { masks, snare }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, snare, At(4, 5));
            match.TryMoveTo(PlayerSide.Player1, At(4, 5));

            Assert.That(match.TryUseCard(PlayerSide.Player1, masks), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.Board.TryGetPieceAt(At(4, 5), out var swapped) && swapped == match.GetPlayer(PlayerSide.Player2).Piece, Is.True);
            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.MoveLock, Is.EqualTo(0));
            Assert.That(Visible(match, PlayerSide.Player1), Has.Count.EqualTo(1));
        }

        [Test]
        public void くくり罠で止まったあと清めの香炉を使うとその手番にまた動ける()
        {
            var snare = Get(CardCatalog.CommonSnare);
            var censer = Get(CardCatalog.BishopCenser);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (4, 6), new[] { snare }, new[] { censer });
            match.TryUseCard(PlayerSide.Player1, snare, At(4, 5));
            match.EndTurn(PlayerSide.Player1);
            match.TryMoveTo(PlayerSide.Player2, At(4, 5));
            Assert.That(match.TryMoveTo(PlayerSide.Player2, At(4, 4)), Is.EqualTo(MatchActionResult.CannotMove));

            match.TryUseCard(PlayerSide.Player2, censer);

            Assert.That(match.TryMoveTo(PlayerSide.Player2, At(4, 4)), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 毒の薔薇に止まった手番に清めの香炉を使うと次の手番から効く分も消える()
        {
            var rose = Get(CardCatalog.QueenPoisonRose);
            var censer = Get(CardCatalog.BishopCenser);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.Rook, (3, 7), new[] { rose }, new[] { censer });
            match.TryUseCard(PlayerSide.Player1, rose, At(3, 6));
            match.EndTurn(PlayerSide.Player1);
            match.TryMoveTo(PlayerSide.Player2, At(3, 6));

            match.TryUseCard(PlayerSide.Player2, censer);
            SkipRound(match);

            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.MoveCostIncreasePerSquare, Is.EqualTo(0));
            Assert.That(MoveCost(match, At(3, 4)), Is.EqualTo(2));
        }

        // ---- 落とし穴 ----

        [Test]
        public void 落とし穴は自分の駒からL字の空きマスに置ける()
        {
            var pitfall = Get(CardCatalog.KnightPitfall);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (4, 5), new[] { pitfall }, new Card[0]);

            Assert.That(Destinations(match, pitfall), Is.EquivalentTo(new[]
            {
                At(2, 5), At(5, 4), At(1, 4), At(5, 2), At(1, 2), At(4, 1), At(2, 1),
            }));
        }

        [Test]
        public void 落とし穴に止まると3ダメージで_止まった人のその次の手番だけ移動補助カードを使えない()
        {
            var pitfall = Get(CardCatalog.KnightPitfall);
            var ferry = Get(CardCatalog.CommonFerry);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (4, 7), new[] { pitfall }, new[] { ferry, ferry, ferry });
            match.TryUseCard(PlayerSide.Player1, pitfall, At(4, 5));
            Assert.That(Visible(match, PlayerSide.Player2), Is.Empty);
            match.EndTurn(PlayerSide.Player1);
            match.TryMoveTo(PlayerSide.Player2, At(4, 6));

            match.TryMoveTo(PlayerSide.Player2, At(4, 5));

            var victim = match.GetPlayer(PlayerSide.Player2);
            Assert.That(victim.Piece.Health.Current, Is.EqualTo(Max - 3));
            Assert.That(Visible(match, PlayerSide.Player1), Is.Empty);
            // 止まった手番の残りには効かない (ユーザーの判断、#134)
            Assert.That(match.TryUseCard(PlayerSide.Player2, ferry, At(4, 3)), Is.EqualTo(MatchActionResult.Success));

            SkipRound(match);

            Assert.That(victim.LastingEffects.MoveSupportBan, Is.EqualTo(1));
            Assert.That(match.TryUseCard(PlayerSide.Player2, ferry, At(4, 1)), Is.EqualTo(MatchActionResult.CannotApply));

            SkipRound(match);

            Assert.That(victim.LastingEffects.MoveSupportBan, Is.EqualTo(0));
            Assert.That(match.TryUseCard(PlayerSide.Player2, ferry, At(4, 1)), Is.EqualTo(MatchActionResult.Success));
        }

        // ---- 毒の薔薇 ----

        [Test]
        public void 毒の薔薇は自分の駒から8方向の3マス以内の空きマスに置ける()
        {
            var rose = Get(CardCatalog.QueenPoisonRose);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (3, 5), new[] { rose }, new Card[0]);

            var destinations = Destinations(match, rose);

            // 8 方向 × 3 マスのうち盤の外と駒のいるマスを除く 駒の向こうのマスにも置ける
            Assert.That(destinations, Has.Count.EqualTo(23));
            Assert.That(destinations, Does.Contain(At(3, 6)));
            Assert.That(destinations, Does.Contain(At(0, 0)));
            Assert.That(destinations, Does.Not.Contain(At(3, 5)));
            Assert.That(destinations, Does.Not.Contain(At(4, 5)));
        }

        [Test]
        public void 毒の薔薇は止まった手番の残りには効かず_その次の手番の通常の移動のコストが1マスにつき1増える()
        {
            var rose = Get(CardCatalog.QueenPoisonRose);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.Rook, (3, 7), new[] { rose }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, rose, At(3, 6));
            match.EndTurn(PlayerSide.Player1);

            match.TryMoveTo(PlayerSide.Player2, At(3, 6));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 3));
            Assert.That(MoveCost(match, At(3, 4)), Is.EqualTo(2));

            SkipRound(match);

            Assert.That(MoveCost(match, At(3, 4)), Is.EqualTo(4));
            Assert.That(MoveCost(match, At(6, 6)), Is.EqualTo(6));

            SkipRound(match);

            Assert.That(MoveCost(match, At(3, 4)), Is.EqualTo(2));
        }

        [Test]
        public void 毒の薔薇はポーンの一番手前の行からの2マスを2マスぶんと数え_鉛の足枷と重なると6()
        {
            // Q-14: 1 + 2 = 3、鉛の足枷とあわせて 2 × 2 + 2 = 6 (ユーザーの判断、#110、#134)
            var rose = Get(CardCatalog.QueenPoisonRose);
            var fan = Get(CardCatalog.QueenFan);
            var shackle = Get(CardCatalog.QueenLeadShackle);
            var match = Start(PieceKind.Queen, (3, 4), PieceKind.Pawn, (2, 7), new[] { shackle, fan, rose }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, rose, At(3, 7));
            // 女王の扇で動かした先が罠のマスなら発動する 自分の手番に発動したので、相手のこれからの手番に効く
            Assert.That(match.TryUseCard(PlayerSide.Player1, fan, At(3, 7)), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player1);

            Assert.That(MoveCost(match, At(3, 5)), Is.EqualTo(3));
            Assert.That(MoveCost(match, At(3, 6)), Is.EqualTo(2));

            var match2 = Start(PieceKind.Queen, (3, 4), PieceKind.Pawn, (2, 7), new[] { shackle, fan, rose }, new Card[0]);
            match2.TryUseCard(PlayerSide.Player1, rose, At(3, 7));
            match2.TryUseCard(PlayerSide.Player1, fan, At(3, 7));
            match2.TryUseCard(PlayerSide.Player1, shackle);
            match2.EndTurn(PlayerSide.Player1);

            Assert.That(MoveCost(match2, At(3, 5)), Is.EqualTo(6));
            Assert.That(MoveCost(match2, At(3, 6)), Is.EqualTo(3));
        }

        [Test]
        public void 毒の薔薇はナイトには1回につき1増やし_鉛の足枷と重なると4()
        {
            var rose = Get(CardCatalog.QueenPoisonRose);
            var fan = Get(CardCatalog.QueenFan);
            var shackle = Get(CardCatalog.QueenLeadShackle);
            var match = Start(PieceKind.Queen, (3, 4), PieceKind.Knight, (2, 7), new[] { shackle, fan, rose }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, rose, At(3, 7));
            match.TryUseCard(PlayerSide.Player1, fan, At(3, 7));
            match.EndTurn(PlayerSide.Player1);

            Assert.That(MoveCost(match, At(4, 5)), Is.EqualTo(3));

            var match2 = Start(PieceKind.Queen, (3, 4), PieceKind.Knight, (2, 7), new[] { shackle, fan, rose }, new Card[0]);
            match2.TryUseCard(PlayerSide.Player1, rose, At(3, 7));
            match2.TryUseCard(PlayerSide.Player1, fan, At(3, 7));
            match2.TryUseCard(PlayerSide.Player1, shackle);
            match2.EndTurn(PlayerSide.Player1);

            Assert.That(MoveCost(match2, At(4, 5)), Is.EqualTo(4));
        }

        [Test]
        public void 毒の薔薇は移動補助カードの移動には効かない()
        {
            var rose = Get(CardCatalog.QueenPoisonRose);
            var fan = Get(CardCatalog.QueenFan);
            var ferry = Get(CardCatalog.CommonFerry);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (5, 6), new[] { fan, rose }, new[] { ferry });
            match.TryUseCard(PlayerSide.Player1, rose, At(5, 5));
            match.TryUseCard(PlayerSide.Player1, fan, At(5, 5));
            match.EndTurn(PlayerSide.Player1);
            var victim = match.GetPlayer(PlayerSide.Player2);
            var before = victim.RemainingCost;

            Assert.That(match.TryUseCard(PlayerSide.Player2, ferry, At(5, 7)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(victim.RemainingCost, Is.EqualTo(before - ferry.Cost));
        }

        [Test]
        public void 毒の薔薇が2つ発動すると重なって1マスにつき2増える()
        {
            // 罠でかかる不利な効果は重なる (ユーザーの判断、#134)
            var rose = Get(CardCatalog.QueenPoisonRose);
            var fan = Get(CardCatalog.QueenFan);
            // 4 枚目は手番の中で引く
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (5, 6), new[] { fan, fan, rose, rose }, new Card[0]);
            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.Success));
            match.TryUseCard(PlayerSide.Player1, rose, At(5, 5));
            match.TryUseCard(PlayerSide.Player1, rose, At(4, 4));
            match.TryUseCard(PlayerSide.Player1, fan, At(5, 5));
            match.TryUseCard(PlayerSide.Player1, fan, At(4, 4));
            match.EndTurn(PlayerSide.Player1);

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 6));
            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.MoveCostIncreasePerSquare, Is.EqualTo(2));
            Assert.That(MoveCost(match, At(4, 5)), Is.EqualTo(3));
        }

        [Test]
        public void 罠でかかった不利な効果は清めの香炉で消せる()
        {
            var rose = Get(CardCatalog.QueenPoisonRose);
            var fan = Get(CardCatalog.QueenFan);
            var censer = Get(CardCatalog.BishopCenser);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (5, 6), new[] { fan, rose }, new[] { censer });
            match.TryUseCard(PlayerSide.Player1, rose, At(5, 5));
            match.TryUseCard(PlayerSide.Player1, fan, At(5, 5));
            match.EndTurn(PlayerSide.Player1);
            Assert.That(MoveCost(match, At(4, 5)), Is.EqualTo(2));

            match.TryUseCard(PlayerSide.Player2, censer);

            Assert.That(MoveCost(match, At(4, 5)), Is.EqualTo(1));
        }

        // ---- 四方の鉄菱 ----

        [Test]
        public void 四方の鉄菱は上下左右の空いた隣にすべて置かれ_相手から見える()
        {
            var caltrops = Get(CardCatalog.CommonCaltrops);
            var match = Start(PieceKind.Rook, (3, 3), PieceKind.King, (3, 4), new[] { caltrops }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, caltrops), Is.EqualTo(MatchActionResult.Success));

            var seen = Visible(match, PlayerSide.Player2);
            Assert.That(seen.Select(v => v.Position), Is.EquivalentTo(new[] { At(3, 2), At(4, 3), At(2, 3) }));
            Assert.That(seen.All(v => v.Kind == PlacedObjectKind.Caltrops && v.Owner == PlayerSide.Player1 && v.IsVisibleToOpponent), Is.True);
        }

        [Test]
        public void 四方の鉄菱は止まるたびに2ダメージで発動しても消えず_相手の次の手番の終わりに消える()
        {
            var caltrops = Get(CardCatalog.CommonCaltrops);
            var match = Start(PieceKind.Rook, (3, 3), PieceKind.King, (3, 4), new[] { caltrops }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, caltrops);
            match.EndTurn(PlayerSide.Player1);
            Assert.That(Visible(match, PlayerSide.Player1), Has.Count.EqualTo(3));
            var victim = match.GetPlayer(PlayerSide.Player2).Piece;

            match.TryMoveTo(PlayerSide.Player2, At(2, 3));
            match.TryMoveTo(PlayerSide.Player2, At(2, 4));
            match.TryMoveTo(PlayerSide.Player2, At(2, 3));

            Assert.That(victim.Health.Current, Is.EqualTo(Max - 4));
            Assert.That(Visible(match, PlayerSide.Player1), Has.Count.EqualTo(3));

            match.EndTurn(PlayerSide.Player2);

            Assert.That(Visible(match, PlayerSide.Player1), Is.Empty);
        }

        [Test]
        public void 四方の鉄菱は空いた隣がなければ使えない()
        {
            // 自分の罠のマスにも置けない 効果を与えられないカードは使えない (仕様書「カードの種類」)
            var caltrops = Get(CardCatalog.CommonCaltrops);
            var snare = Get(CardCatalog.CommonSnare);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (1, 0), new[] { caltrops, snare }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, snare, At(0, 1));
            var before = match.GetPlayer(PlayerSide.Player1).RemainingCost;

            Assert.That(match.TryUseCard(PlayerSide.Player1, caltrops), Is.EqualTo(MatchActionResult.CannotApply));

            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(before));
        }

        [Test]
        public void 四方の鉄菱を2回使うと前の分も残る()
        {
            // 鉄菱には置ける数の上限がない (ユーザーの判断、#134) 自分の駒が自分の鉄菱に止まっても発動しない
            var caltrops = Get(CardCatalog.CommonCaltrops);
            var match = Start(PieceKind.Rook, (3, 3), PieceKind.King, (7, 7), new[] { caltrops, caltrops }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, caltrops);
            match.TryMoveTo(PlayerSide.Player1, At(3, 4));

            Assert.That(match.TryUseCard(PlayerSide.Player1, caltrops), Is.EqualTo(MatchActionResult.Success));

            Assert.That(Visible(match, PlayerSide.Player1).Select(v => v.Position), Is.EquivalentTo(new[]
            {
                At(3, 4), At(3, 2), At(4, 3), At(2, 3), At(3, 5), At(3, 3), At(4, 4), At(2, 4),
            }));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current, Is.EqualTo(Max));
        }

        // ---- 角灯 ----

        [Test]
        public void 角灯は使ったときに盤にある相手の罠を見えるようにして1枚引く_あとから置かれた罠は見えない()
        {
            var snare = Get(CardCatalog.CommonSnare);
            var pitfall = Get(CardCatalog.KnightPitfall);
            var lantern = Get(CardCatalog.CommonLantern);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (7, 7), new[] { pitfall, snare }, new[] { lantern });
            match.TryUseCard(PlayerSide.Player1, snare, At(2, 2));
            match.EndTurn(PlayerSide.Player1);
            var viewer = match.GetPlayer(PlayerSide.Player2);
            var hand = viewer.HandCount;

            Assert.That(match.TryUseCard(PlayerSide.Player2, lantern), Is.EqualTo(MatchActionResult.Success));

            Assert.That(viewer.HandCount, Is.EqualTo(hand));
            Assert.That(Visible(match, PlayerSide.Player2), Is.EqualTo(new[]
            {
                new PlacedObjectView(PlacedObjectKind.Snare, PlayerSide.Player1, At(2, 2), true),
            }));

            match.EndTurn(PlayerSide.Player2);
            match.TryUseCard(PlayerSide.Player1, pitfall, At(4, 5));

            Assert.That(Visible(match, PlayerSide.Player2).Select(v => v.Kind), Is.EqualTo(new[] { PlacedObjectKind.Snare }));
            Assert.That(Visible(match, PlayerSide.Player1), Has.Count.EqualTo(2));
        }

        [Test]
        public void 角灯で見えた相手の罠のマスは自分の罠の候補に出ず_置いた人には相手に見えていると出る()
        {
            var snare = Get(CardCatalog.CommonSnare);
            var lantern = Get(CardCatalog.CommonLantern);
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (7, 7), new[] { snare }, new[] { snare, lantern });
            match.TryUseCard(PlayerSide.Player1, snare, At(2, 2));
            match.EndTurn(PlayerSide.Player1);
            Assert.That(Destinations(match, snare), Does.Contain(At(2, 2)));

            match.TryUseCard(PlayerSide.Player2, lantern);

            Assert.That(Destinations(match, snare), Does.Not.Contain(At(2, 2)));
            Assert.That(Visible(match, PlayerSide.Player1), Is.EqualTo(new[]
            {
                new PlacedObjectView(PlacedObjectKind.Snare, PlayerSide.Player1, At(2, 2), true),
            }));
        }

        // ---- 女王の扇 ----

        [Test]
        public void 女王の扇の行き先は相手の駒のまわり8マスの空きマス()
        {
            var fan = Get(CardCatalog.QueenFan);
            var match = Start(PieceKind.Queen, (6, 6), PieceKind.King, (7, 7), new[] { fan }, new Card[0]);

            Assert.That(Destinations(match, fan), Is.EquivalentTo(new[] { At(6, 7), At(7, 6) }));
        }

        [Test]
        public void 女王の扇は相手の駒を動かし_くくり罠で止まった駒もまた動かせる()
        {
            // くくり罠が止めるのは自分で動かす移動だけ 相手の女王の扇で動かされるのは止めない (ユーザーの判断、#134)
            var snare = Get(CardCatalog.CommonSnare);
            var fan = Get(CardCatalog.QueenFan);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (5, 5), new[] { fan, fan, snare }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, snare, At(5, 4));

            Assert.That(match.TryUseCard(PlayerSide.Player1, fan, At(5, 4)), Is.EqualTo(MatchActionResult.Success));

            var victim = match.GetPlayer(PlayerSide.Player2);
            Assert.That(match.Board.TryGetPieceAt(At(5, 4), out var moved) && moved == victim.Piece, Is.True);
            Assert.That(victim.LastingEffects.MoveLock, Is.EqualTo(1));
            Assert.That(match.TryUseCard(PlayerSide.Player1, fan, At(6, 3)), Is.EqualTo(MatchActionResult.Success));

            // 「その手番」は 1P の手番なので、2P の手番には動ける
            match.EndTurn(PlayerSide.Player1);

            Assert.That(victim.LastingEffects.MoveLock, Is.EqualTo(0));
            Assert.That(match.TryMoveTo(PlayerSide.Player2, At(6, 2)), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 女王の扇で斜め前へ動かされたポーンは持ち主の斜め前の回数に数え_通常の移動には数えない()
        {
            // だれが動かしても動いた駒の持ち主に数える (ユーザーの判断、#120) 扇の移動はカードによる移動なので、通常の移動の回数と移動のコストには入らない (#120)
            // 罠のダメージは数える欄に触れない
            var rose = Get(CardCatalog.QueenPoisonRose);
            var fan = Get(CardCatalog.QueenFan);
            var match = Start(PieceKind.Queen, (2, 3), PieceKind.Pawn, (3, 6), new[] { fan, rose }, new Card[0]);
            match.TryUseCard(PlayerSide.Player1, rose, At(4, 5));

            // 2P から見て (3, 6) から (4, 5) は斜め前
            Assert.That(match.TryUseCard(PlayerSide.Player1, fan, At(4, 5)), Is.EqualTo(MatchActionResult.Success));

            var user = match.GetPlayer(PlayerSide.Player1);
            var victim = match.GetPlayer(PlayerSide.Player2);
            Assert.That(victim.Piece.Health.Current, Is.EqualTo(Max - 3));
            Assert.That(victim.ForwardDiagonalSteps, Is.EqualTo(1));
            Assert.That(user.ForwardDiagonalSteps, Is.EqualTo(0));
            Assert.That(user.NormalMovesThisTurn, Is.EqualTo(0));
            Assert.That(user.MoveCostThisTurn, Is.EqualTo(0));
            Assert.That(victim.NormalMovesThisTurn, Is.EqualTo(0));
        }

        [Test]
        public void 女王の扇は空いていないマスへは動かせない()
        {
            var fan = Get(CardCatalog.QueenFan);
            var match = Start(PieceKind.Queen, (4, 4), PieceKind.King, (5, 5), new[] { fan }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, fan, At(4, 4)), Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(match.TryUseCard(PlayerSide.Player1, fan, At(5, 7)), Is.EqualTo(MatchActionResult.CannotApply));
        }

        // ---- 攻撃・回復のカード (#137) との関わり ----

        [Test]
        public void 罠のダメージは朝霧では減らない()
        {
            // 朝霧が減らすのは攻撃カードのダメージだけ 罠は攻撃カードではない (仕様書「罠」)
            var rose = Get(CardCatalog.QueenPoisonRose);
            var fan = Get(CardCatalog.QueenFan);
            var fog = Get(CardCatalog.CommonMorningFog);
            var match = Start(PieceKind.Queen, (3, 3), PieceKind.King, (5, 6), new[] { rose, fan }, new[] { fog });
            match.TryUseCard(PlayerSide.Player1, rose, At(5, 5));
            match.EndTurn(PlayerSide.Player1);
            Assert.That(match.TryUseCard(PlayerSide.Player2, fog), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player2);

            Assert.That(match.TryUseCard(PlayerSide.Player1, fan, At(5, 5)), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player1).LastingEffects.AttackDamageReduction, Is.EqualTo(1));
            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 3));
        }

        [Test]
        public void 落とし穴の次の手番の効果と薬草の干し場の手番の始めの回復はどちらも働く()
        {
            var pitfall = Get(CardCatalog.KnightPitfall);
            var herb = Get(CardCatalog.CommonHerbDrying);
            var match = Start(PieceKind.Knight, (3, 3), PieceKind.King, (4, 7), new[] { pitfall }, new[] { herb });
            match.TryUseCard(PlayerSide.Player1, pitfall, At(4, 5));
            match.EndTurn(PlayerSide.Player1);
            match.TryMoveTo(PlayerSide.Player2, At(4, 6));
            match.TryMoveTo(PlayerSide.Player2, At(4, 5));
            Assert.That(match.TryUseCard(PlayerSide.Player2, herb), Is.EqualTo(MatchActionResult.Success));
            var victim = match.GetPlayer(PlayerSide.Player2);
            Assert.That(victim.Piece.Health.Current, Is.EqualTo(Max - 2));

            SkipRound(match);

            Assert.That(victim.Piece.Health.Current, Is.EqualTo(Max));
            Assert.That(victim.LastingEffects.MoveSupportBan, Is.EqualTo(1));

            SkipRound(match);

            // 薬草の干し場の 2 回目も済み、続く効果は残らない
            Assert.That(Active(victim), Is.Empty);
        }

        // ---- 問い合わせ ----

        [Test]
        public void 問い合わせは引数を確かめる()
        {
            var match = Start(PieceKind.Queen, (0, 0), PieceKind.King, (7, 7), new Card[0], new Card[0]);

            Assert.That(() => match.GetPlacedObjects(PlayerSide.Player1, null), Throws.ArgumentNullException);
            Assert.That(() => match.GetPlacedObjects((PlayerSide)99, new List<PlacedObjectView>()), Throws.TypeOf<System.ArgumentOutOfRangeException>());
        }
    }
}
