using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using NUnit.Framework;
using static Chess.Core.Tests.Cards.LastingEffectMatches;

namespace Chess.Core.Tests.Cards
{
    /// <summary>
    /// 攻撃・回復などの採用カード 5 枚 (流れ星・四隅のつむじ・朝霧・野営の鍋・薬草の干し場、仕様書「カード一覧」) の値と効果のテスト (#137)
    /// </summary>
    public class AttackHealCardTests
    {
        /// <summary>体力の最大 (20)</summary>
        private static readonly int Max = LastingEffectMatches.Config.MaxHealth;

        /// <summary>カタログのカード</summary>
        private static Card Get(string id) => CardCatalog.Get(id);

        /// <summary>決めた並びの値を順に返す乱数 範囲の上限を超える値は上限で割った余りにする</summary>
        private sealed class SequenceRandom : Random
        {
            /// <summary>返す値</summary>
            private readonly int[] _values;

            /// <summary>次に返す位置</summary>
            private int _next;

            /// <summary>返す値の並びを決めて作る</summary>
            public SequenceRandom(params int[] values)
            {
                _values = values;
            }

            /// <summary>並びの次の値を、上限で割った余りにして返す</summary>
            public override int Next(int maxValue) => _values[_next++ % _values.Length] % maxValue;
        }

        // ---- 値 ----

        [TestCase(CardCatalog.CommonFourWinds, "四隅のつむじ", CardKind.Attack, 3)]
        [TestCase(CardCatalog.CommonFallingStar, "流れ星", CardKind.Attack, 4)]
        [TestCase(CardCatalog.CommonMorningFog, "朝霧", CardKind.Special, 2)]
        [TestCase(CardCatalog.CommonFieldKitchen, "野営の鍋", CardKind.Heal, 3)]
        [TestCase(CardCatalog.CommonHerbDrying, "薬草の干し場", CardKind.Heal, 2)]
        public void 仕様書の名前と種類とコストを持つ共通のカード(string id, string name, CardKind kind, int cost)
        {
            var card = Get(id);

            Assert.That(card.Name, Is.EqualTo(name));
            Assert.That(card.Kind, Is.EqualTo(kind));
            Assert.That(card.Cost, Is.EqualTo(cost));
            Assert.That(card.DeckType, Is.EqualTo(DeckType.Common));
            Assert.That(card.UsesDestination, Is.False);
            Assert.That(CardCatalog.Get(id), Is.SameAs(card));
        }

        // ---- 四隅のつむじ ----

        [Test]
        public void 四隅のつむじの範囲は盤の四隅の2x2の16マス()
        {
            var winds = (AttackCard)Get(CardCatalog.CommonFourWinds);
            var match = Start(PieceKind.King, (3, 3), PieceKind.King, (4, 4), new Card[0], new Card[0]);
            var context = new CardContext(winds, match.GetPlayer(PlayerSide.Player1), match.GetPlayer(PlayerSide.Player2), match.Board);
            var squares = new List<BoardPosition>();

            winds.Range.GetPositions(context, squares);

            Assert.That(squares, Has.Count.EqualTo(16));
            foreach (var corner in new[] { (0, 0), (6, 0), (0, 6), (6, 6) })
            {
                for (var dx = 0; dx < 2; dx++)
                {
                    for (var dy = 0; dy < 2; dy++)
                    {
                        Assert.That(squares, Does.Contain(new BoardPosition(corner.Item1 + dx, corner.Item2 + dy)));
                    }
                }
            }
            Assert.That(squares, Does.Not.Contain(new BoardPosition(2, 0)));
            Assert.That(squares, Does.Not.Contain(new BoardPosition(2, 2)));
        }

        [Test]
        public void 四隅のつむじは四隅にいる相手と自分の両方にダメージ3を与える()
        {
            var winds = Get(CardCatalog.CommonFourWinds);
            var match = Start(PieceKind.King, (0, 1), PieceKind.King, (7, 6), new[] { winds }, new Card[0]);

            Assert.That(match.TryUseCard(PlayerSide.Player1, winds), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current, Is.EqualTo(Max - 3));
            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 3));
        }

        [Test]
        public void 四隅のつむじは四隅の外にいる駒には当たらない()
        {
            var winds = Get(CardCatalog.CommonFourWinds);
            var match = Start(PieceKind.King, (2, 0), PieceKind.King, (3, 3), new[] { winds }, new Card[0]);

            match.TryUseCard(PlayerSide.Player1, winds);

            Assert.That(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current, Is.EqualTo(Max));
            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max));
        }

        // ---- 流れ星 ----

        [Test]
        public void 流れ星は相手の駒を中心とする3x3の9マスから3マスを選んで相手と自分にダメージ4を与える()
        {
            var star = Get(CardCatalog.CommonFallingStar);
            // 相手 (3, 5) の 3×3 を X の小さい順、Y の小さい順に並べた 5 番目 (添字 4) が中心
            // 乱数が 4、0、0 を返すと、中心 (3, 5) と (2, 5)、(2, 6) の 3 マスが選ばれる
            var match = Start(PieceKind.King, (2, 6), PieceKind.King, (3, 5), new[] { star }, new Card[0], new SequenceRandom(4, 0, 0));

            Assert.That(match.TryUseCard(PlayerSide.Player1, star), Is.EqualTo(MatchActionResult.Success));

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 4));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current, Is.EqualTo(Max - 4));
        }

        [Test]
        public void 流れ星は選ばれなかったマスの駒には当たらない()
        {
            var star = Get(CardCatalog.CommonFallingStar);
            // 乱数が 4、0、0 を返すと (3, 5)、(2, 5)、(2, 6) が選ばれ、自分のいる (3, 6) は選ばれない
            var match = Start(PieceKind.King, (3, 6), PieceKind.King, (3, 5), new[] { star }, new Card[0], new SequenceRandom(4, 0, 0));

            match.TryUseCard(PlayerSide.Player1, star);

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 4));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current, Is.EqualTo(Max));
        }

        [Test]
        public void 流れ星の3マスは重ならない()
        {
            var star = Get(CardCatalog.CommonFallingStar);
            // 相手 (0, 5) の 3×3 のうち盤の上の 6 マスを X、Y の小さい順に並べると、乱数がいつも 0 を返すとき先頭から (0, 4)、(0, 5)、(0, 6) が選ばれる
            // 同じマスを重ねて選んでいれば (0, 6) には当たらない
            var match = Start(PieceKind.King, (0, 6), PieceKind.King, (0, 5), new[] { star }, new Card[0], new SequenceRandom(0));

            match.TryUseCard(PlayerSide.Player1, star);

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 4));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current, Is.EqualTo(Max - 4));
        }

        [Test]
        public void 流れ星は相手が盤の端にいるとき盤の上のマスだけから3マスを選ぶ()
        {
            var star = Get(CardCatalog.CommonFallingStar);
            // 相手 (0, 0) の 3×3 のうち盤の上の (0, 0)、(0, 1)、(1, 0)、(1, 1) の 4 マスから選ぶ
            // 乱数が 3、0、0 を返すと (1, 1)、(0, 1)、(1, 0) が選ばれ、相手のいる (0, 0) は選ばれない
            var match = Start(PieceKind.King, (1, 1), PieceKind.King, (0, 0), new[] { star }, new Card[0], new SequenceRandom(3, 0, 0));

            match.TryUseCard(PlayerSide.Player1, star);

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current, Is.EqualTo(Max - 4));
        }

        [Test]
        public void 流れ星は同じ乱数の並びなら同じ結果になる()
        {
            var star = Get(CardCatalog.CommonFallingStar);
            var results = new List<int>();
            for (var run = 0; run < 2; run++)
            {
                var match = Start(PieceKind.King, (3, 6), PieceKind.King, (3, 5), new[] { star }, new Card[0], new Random(7));
                match.TryUseCard(PlayerSide.Player1, star);
                results.Add(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current * 100 + match.GetPlayer(PlayerSide.Player2).Piece.Health.Current);
            }

            Assert.That(results[1], Is.EqualTo(results[0]));
        }

        [Test]
        public void 使う前の問い合わせは乱数を使わず_9マスのどこかに駒がいれば対象ありになる()
        {
            var star = (AttackCard)Get(CardCatalog.CommonFallingStar);
            // 乱数が 4、0、0 を返すと (3, 5)、(2, 5)、(2, 6) が選ばれる 問い合わせのあとに使って、この並びどおりのマスに当たれば、問い合わせは並びを進めていない
            var match = Start(PieceKind.King, (2, 6), PieceKind.King, (3, 5), new Card[] { star }, new Card[0], new SequenceRandom(4, 0, 0));
            // 乱数を持たない場面で問い合わせても失敗しない (選ぶ処理を通れば乱数がなくて失敗する)
            var near = new CardContext(star, match.GetPlayer(PlayerSide.Player1), match.GetPlayer(PlayerSide.Player2), match.Board);

            // 相手自身が 3×3 の中心にいるので、どのマスが選ばれても使う前は「対象あり」と言える
            for (var i = 0; i < 5; i++)
            {
                Assert.That(star.HasTarget(near, new List<BoardPosition>()), Is.True);
            }

            match.TryUseCard(PlayerSide.Player1, star);

            Assert.That(match.GetPlayer(PlayerSide.Player2).Piece.Health.Current, Is.EqualTo(Max - 4));
            Assert.That(match.GetPlayer(PlayerSide.Player1).Piece.Health.Current, Is.EqualTo(Max - 4));
        }

        // ---- 朝霧 ----

        [Test]
        public void 朝霧を使うと相手の欄に攻撃カードのダメージ減が書かれ_有利でなく重ねがけできる()
        {
            var fog = Get(CardCatalog.CommonMorningFog);
            var match = Start(PieceKind.King, (3, 1), PieceKind.Rook, (3, 5), new[] { fog }, new Card[0]);

            match.TryUseCard(PlayerSide.Player1, fog);

            var opponent = match.GetPlayer(PlayerSide.Player2);
            Assert.That(Active(opponent), Is.EqualTo(new[] { new LastingEffect(LastingEffectKind.AttackDamageReduction, 1, LastingEffectExpiry.OwnTurnEnd) }));
            Assert.That(Active(match.GetPlayer(PlayerSide.Player1)), Is.Empty);
            Assert.That(LastingEffects.IsDebuff(LastingEffectKind.AttackDamageReduction), Is.True);
            Assert.That(LastingEffects.IsStackable(LastingEffectKind.AttackDamageReduction), Is.True);
        }

        [Test]
        public void 朝霧のあと相手の攻撃カードのダメージは1減り_相手の手番の終わりに消える()
        {
            var fog = Get(CardCatalog.CommonMorningFog);
            var ram = Get(CardCatalog.RookBatteringRam);
            // 2P のルークの破城槌は前方 (下) の縦一列にダメージ 3
            var match = Start(PieceKind.King, (3, 1), PieceKind.Rook, (3, 5), new[] { fog }, new[] { ram, ram, ram });
            var self = match.GetPlayer(PlayerSide.Player1).Piece;

            match.TryUseCard(PlayerSide.Player1, fog);
            match.EndTurn(PlayerSide.Player1);
            // 朝霧を使った人の手番の終わりでは消えていない
            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.AttackDamageReduction, Is.EqualTo(1));
            match.TryUseCard(PlayerSide.Player2, ram);
            match.TryUseCard(PlayerSide.Player2, ram);

            Assert.That(self.Health.Current, Is.EqualTo(Max - 2 - 2));

            SkipRound(match);
            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.AttackDamageReduction, Is.EqualTo(0));
        }

        [Test]
        public void 朝霧は相手の移動補助カードのダメージには効かない()
        {
            var fog = Get(CardCatalog.CommonMorningFog);
            var siege = Get(CardCatalog.RookSiegeTower);
            // 2P の攻城塔は (3, 4) へ進むと、隣の (3, 3) にいる相手にダメージ 3
            var match = Start(PieceKind.King, (3, 3), PieceKind.Rook, (3, 5), new[] { fog }, new[] { siege });
            var self = match.GetPlayer(PlayerSide.Player1).Piece;

            match.TryUseCard(PlayerSide.Player1, fog);
            match.EndTurn(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player2, siege, new BoardPosition(3, 4));

            Assert.That(self.Health.Current, Is.EqualTo(Max - 3));
        }

        [Test]
        public void 朝霧を2枚使うと重なってダメージが2減り_0より下にはならない()
        {
            var fog = Get(CardCatalog.CommonMorningFog);
            var logs = Get(CardCatalog.CommonLogs);
            // 転がる丸太はダメージ 2 前方 2 マス目の横一列
            var match = Start(PieceKind.King, (3, 3), PieceKind.Rook, (3, 5), new[] { fog, fog }, new[] { logs });
            var self = match.GetPlayer(PlayerSide.Player1).Piece;

            match.TryUseCard(PlayerSide.Player1, fog);
            match.TryUseCard(PlayerSide.Player1, fog);
            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.AttackDamageReduction, Is.EqualTo(2));
            match.EndTurn(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player2, logs);

            Assert.That(self.Health.Current, Is.EqualTo(Max));
        }

        [Test]
        public void 朝霧は清めの香炉で消える()
        {
            var fog = Get(CardCatalog.CommonMorningFog);
            var censer = Get(CardCatalog.BishopCenser);
            var match = Start(PieceKind.King, (3, 1), PieceKind.Bishop, (3, 5), new[] { fog }, new[] { censer });

            match.TryUseCard(PlayerSide.Player1, fog);
            match.EndTurn(PlayerSide.Player1);
            match.TryUseCard(PlayerSide.Player2, censer);

            Assert.That(match.GetPlayer(PlayerSide.Player2).LastingEffects.AttackDamageReduction, Is.EqualTo(0));
        }

        // ---- 野営の鍋 ----

        [Test]
        public void 野営の鍋は使ったカード以外の手札の枚数だけ回復する()
        {
            var kitchen = Get(CardCatalog.CommonFieldKitchen);
            var well = Get(CardCatalog.CommonVillageWell);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { well, well, kitchen }, new Card[0]);
            var self = match.GetPlayer(PlayerSide.Player1).Piece;
            self.Health.Damage(10);

            // 手札は 3 枚 (鍋と井戸 2 枚) で、鍋は数えないので 2 回復
            Assert.That(match.TryUseCard(PlayerSide.Player1, kitchen), Is.EqualTo(MatchActionResult.Success));

            Assert.That(self.Health.Current, Is.EqualTo(Max - 10 + 2));
        }

        [Test]
        public void 野営の鍋を使う前の問い合わせも使ったカードを数えない()
        {
            var kitchen = (HealCard)Get(CardCatalog.CommonFieldKitchen);
            var well = Get(CardCatalog.CommonVillageWell);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { well, well, kitchen }, new Card[0]);
            match.GetPlayer(PlayerSide.Player1).Piece.Health.Damage(10);
            var context = new CardContext(kitchen, match.GetPlayer(PlayerSide.Player1), match.GetPlayer(PlayerSide.Player2), match.Board);

            Assert.That(kitchen.PreviewHealAmount(context), Is.EqualTo(2));
            Assert.That(kitchen.HasNoEffect(context), Is.False);
        }

        [Test]
        public void 野営の鍋は手札が鍋だけなら回復せず_使えて回復の回数にも数えない()
        {
            var kitchen = Get(CardCatalog.CommonFieldKitchen);
            var well = Get(CardCatalog.CommonVillageWell);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { well, well, kitchen }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            player.Piece.Health.Damage(15);
            match.TryUseCard(PlayerSide.Player1, well);
            match.TryUseCard(PlayerSide.Player1, well);
            var healCount = player.HealCount;
            var before = player.Piece.Health.Current;

            // 手札は鍋だけ
            Assert.That(match.TryUseCard(PlayerSide.Player1, kitchen), Is.EqualTo(MatchActionResult.Success));

            Assert.That(player.Piece.Health.Current, Is.EqualTo(before));
            Assert.That(player.HealCount, Is.EqualTo(healCount));
        }

        [Test]
        public void 野営の鍋は体力が満タンなら回復の回数に数えない()
        {
            var kitchen = Get(CardCatalog.CommonFieldKitchen);
            var well = Get(CardCatalog.CommonVillageWell);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { well, well, kitchen }, new Card[0]);

            match.TryUseCard(PlayerSide.Player1, kitchen);

            Assert.That(match.GetPlayer(PlayerSide.Player1).HealCount, Is.EqualTo(0));
        }

        [Test]
        public void 野営の鍋の回復は上限の20で切られる()
        {
            var kitchen = Get(CardCatalog.CommonFieldKitchen);
            var well = Get(CardCatalog.CommonVillageWell);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { well, well, kitchen }, new Card[0]);
            var self = match.GetPlayer(PlayerSide.Player1).Piece;
            self.Health.Damage(1);

            match.TryUseCard(PlayerSide.Player1, kitchen);

            Assert.That(self.Health.Current, Is.EqualTo(Max));
        }

        // ---- 薬草の干し場 ----

        [Test]
        public void 薬草の干し場は使うとすぐ1回復し_次と次の次の自分の手番の始めに2回復する()
        {
            var herb = Get(CardCatalog.CommonHerbDrying);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { herb }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            player.Piece.Health.Damage(15);

            match.TryUseCard(PlayerSide.Player1, herb);
            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max - 15 + 1));
            Assert.That(Active(player), Is.EqualTo(new[]
            {
                new LastingEffect(LastingEffectKind.HealAtTurnStart, 2, LastingEffectExpiry.OwnTurnStart),
                new LastingEffect(LastingEffectKind.HealAtTurnStart, 2, LastingEffectExpiry.OwnSecondTurnStart),
            }));

            SkipRound(match);
            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max - 15 + 1 + 2));
            Assert.That(Active(player), Is.EqualTo(new[] { new LastingEffect(LastingEffectKind.HealAtTurnStart, 2, LastingEffectExpiry.OwnTurnStart) }));

            SkipRound(match);
            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max - 15 + 1 + 2 + 2));
            Assert.That(Active(player), Is.Empty);

            SkipRound(match);
            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max - 15 + 1 + 2 + 2));
        }

        [Test]
        public void 薬草の干し場は回復の回数に数え_満タンで増えない分は数えない()
        {
            var herb = Get(CardCatalog.CommonHerbDrying);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { herb }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            player.Piece.Health.Damage(2);

            // 使ったときの 1 回復で 1 回、次の手番の始めの 2 回復で体力が 1 増えるので 1 回、その次は満タンなので数えない
            match.TryUseCard(PlayerSide.Player1, herb);
            SkipRound(match);
            SkipRound(match);

            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max));
            Assert.That(player.HealCount, Is.EqualTo(2));
        }

        [Test]
        public void 薬草の干し場を2枚使うと重なり_それぞれの手番の始めに4回復する()
        {
            var herb = Get(CardCatalog.CommonHerbDrying);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { herb, herb }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            player.Piece.Health.Damage(19);

            match.TryUseCard(PlayerSide.Player1, herb);
            match.TryUseCard(PlayerSide.Player1, herb);
            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max - 19 + 2));

            SkipRound(match);
            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max - 19 + 2 + 4));
            SkipRound(match);
            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max - 19 + 2 + 4 + 4));
        }

        [Test]
        public void 薬草の干し場を別の手番に使うと_それぞれの手番ぶんが続く()
        {
            var herb = Get(CardCatalog.CommonHerbDrying);
            var match = Start(PieceKind.King, (3, 1), PieceKind.King, (0, 7), new[] { herb, herb }, new Card[0]);
            var player = match.GetPlayer(PlayerSide.Player1);
            player.Piece.Health.Damage(19);

            match.TryUseCard(PlayerSide.Player1, herb);
            SkipRound(match);
            // 1 枚目の 1 回目 (+2) のあと、2 枚目を使う (+1)
            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max - 19 + 1 + 2));
            match.TryUseCard(PlayerSide.Player1, herb);
            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max - 19 + 1 + 2 + 1));

            // 次の手番の始めは、1 枚目の 2 回目と 2 枚目の 1 回目が重なって 4 回復
            SkipRound(match);
            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max - 19 + 1 + 2 + 1 + 4));
            // その次は 2 枚目の 2 回目だけ 2 回復
            SkipRound(match);
            Assert.That(player.Piece.Health.Current, Is.EqualTo(Max - 19 + 1 + 2 + 1 + 4 + 2));
        }

        [Test]
        public void 薬草の干し場は有利な効果で重ねがけでき_清めの香炉では消えない()
        {
            Assert.That(LastingEffects.IsDebuff(LastingEffectKind.HealAtTurnStart), Is.False);
            Assert.That(LastingEffects.IsStackable(LastingEffectKind.HealAtTurnStart), Is.True);
        }
    }
}
