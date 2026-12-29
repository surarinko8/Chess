using System;
using System.Collections.Generic;
using System.Linq;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Turns;
using NUnit.Framework;

namespace Chess.Core.Tests.Cards
{
    /// <summary>カードの効果の部品 (CardEffect) の並びと、試合 (Match.TryUseCard) からの実行のテスト (#107、docs/decisions/0024)</summary>
    public class CardEffectTests
    {
        private static readonly GameConfig Config = GameConfig.Standard;

        /// <summary>シャッフルしても並びを変えない乱数 (Fisher-Yates で毎回 j = i になる) 山札の並びどおりに配るため</summary>
        internal sealed class NoShuffleRandom : Random
        {
            public override int Next(int maxValue) => maxValue - 1;
        }

        /// <summary>何もしない部品 手札を埋めるだけのカードに使う</summary>
        internal sealed class NoOpEffect : CardEffect
        {
            protected override void Apply(CardContext context)
            {
            }
        }

        /// <summary>実行された順番を共有の記録に書く部品 与えられるかもテストから切り替えられる</summary>
        private sealed class LogEffect : CardEffect
        {
            private readonly List<string> _log;
            private readonly string _name;

            public bool Applicable = true;

            public LogEffect(List<string> log, string name)
            {
                _log = log;
                _name = name;
            }

            public override bool CanApply(CardContext context) => Applicable;

            protected override void Apply(CardContext context)
            {
                _log.Add(_name);
            }
        }

        /// <summary>使ったときに見えた両者の状態を記録する部品</summary>
        private sealed class ProbeEffect : CardEffect
        {
            public CardContext Seen;
            public (int Hand, int Deck, int Discard, int Cost, int Health) PlayerSeen;
            public (int Hand, int Deck, int Discard, int Cost, int Health) OpponentSeen;

            protected override void Apply(CardContext context)
            {
                Seen = context;
                PlayerSeen = Read(context.Player);
                OpponentSeen = Read(context.Opponent);
                // 相手の駒の体力にも触れられる (攻撃の部品と同じく駒から変える)
                context.Opponent.Piece.Health.Damage(1);
            }

            private static (int, int, int, int, int) Read(CardPlayer player)
            {
                return (player.HandCount, player.DeckCount, player.DiscardCount, player.RemainingCost, player.Piece.Health.Current);
            }
        }

        /// <summary>手札を埋めるだけのカード</summary>
        internal static readonly Card Filler = new SpecialCard("仮の札", 0, DeckType.Common, new CardEffect[] { new NoOpEffect() });

        private Piece _piece1;
        private Piece _piece2;
        private GameBoard _board;

        /// <summary>
        /// 1P (キング) を (3, 0)、2P (クイーン) を (3, 7) に置き、1P が先攻の試合を始める
        /// 山札はシャッフルせず末尾から配るので、1P の手札は deck1 の末尾 3 枚、2P は deck2 の末尾 4 枚になる
        /// </summary>
        private Match<Card> MakeStarted(IEnumerable<Card> deck1, IEnumerable<Card> deck2, int cost = 10, GameConfig config = null)
        {
            config = config ?? Config;
            _board = new GameBoard(config);
            _piece1 = new Piece(PieceKind.King, PlayerSide.Player1, config);
            _piece2 = new Piece(PieceKind.Queen, PlayerSide.Player2, config);
            _board.Place(_piece1, new BoardPosition(3, 0));
            _board.Place(_piece2, new BoardPosition(3, 7));
            var match = new Match<Card>(config, _board, _piece1, _piece2,
                new DeckPile<Card>(deck1, new NoShuffleRandom()), new DeckPile<Card>(deck2, new NoShuffleRandom()),
                new FixedCostSupply(cost), PlayerSide.Player1);
            match.Start();
            return match;
        }

        private static IEnumerable<Card> Fillers(int count) => Enumerable.Repeat(Filler, count);

        /// <summary>失敗した操作で変わってはいけない値をまとめて取る</summary>
        private static (int Cost, int Hand, int Deck, int Discard) Snapshot(PlayerState<Card> player)
        {
            return (player.RemainingCost, player.Hand.Count, player.DeckCount, player.DiscardCount);
        }

        // ---- 部品の並び ----

        [Test]
        public void 部品は並べた順に試合から実行される()
        {
            var log = new List<string>();
            var card = new SpecialCard("仮", 1, DeckType.Common, new CardEffect[] { new LogEffect(log, "1"), new LogEffect(log, "2"), new LogEffect(log, "3") });
            var match = MakeStarted(Fillers(10).Append(card), Fillers(10));

            var result = match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.Success));
            Assert.That(log, Is.EqualTo(new[] { "1", "2", "3" }));
        }

        [Test]
        public void カードは部品の並びを持つ()
        {
            var first = new NoOpEffect();
            var second = new NoOpEffect();
            var card = new SpecialCard("仮", 1, DeckType.Common, new CardEffect[] { first, second });

            Assert.That(card.Kind, Is.EqualTo(CardKind.Special));
            Assert.That(card.Effects, Is.EqualTo(new CardEffect[] { first, second }));
        }

        [Test]
        public void 部品の並びは作った後に変えられない()
        {
            var effects = new CardEffect[] { new NoOpEffect() };
            var card = new SpecialCard("仮", 1, DeckType.Common, effects);

            effects[0] = null;

            Assert.That(card.Effects[0], Is.Not.Null);
            Assert.That(card.Effects, Is.Not.InstanceOf<CardEffect[]>());
        }

        [Test]
        public void 部品は使った人と相手の駒_手札_山札_捨て札_コスト_体力に触れられる()
        {
            var probe = new ProbeEffect();
            var card = new SpecialCard("仮", 2, DeckType.Common, new CardEffect[] { probe });
            var match = MakeStarted(Fillers(10).Append(card), Fillers(20));

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(probe.Seen.Card, Is.SameAs(card));
            Assert.That(probe.Seen.User, Is.SameAs(_piece1));
            Assert.That(probe.Seen.Board, Is.SameAs(_board));
            Assert.That(probe.Seen.Player, Is.SameAs(match.GetPlayer(PlayerSide.Player1)));
            Assert.That(probe.Seen.Opponent, Is.SameAs(match.GetPlayer(PlayerSide.Player2)));
            Assert.That(probe.Seen.Player.Side, Is.EqualTo(PlayerSide.Player1));
            Assert.That(probe.Seen.Opponent.Side, Is.EqualTo(PlayerSide.Player2));
            // 払って捨て札に置いた後に効果を与えるので、手札は 2 枚・捨て札は 1 枚・コストは 10 - 2 に見える
            Assert.That(probe.PlayerSeen, Is.EqualTo((2, 8, 1, 8, 20)));
            Assert.That(probe.OpponentSeen, Is.EqualTo((4, 16, 0, 0, 20)));
            Assert.That(_piece2.Health.Current, Is.EqualTo(19));
        }

        [Test]
        public void 部品が1つでも与えられなければ使えず_手札もコストも変わらず_ほかの部品も実行しない()
        {
            var log = new List<string>();
            var blocked = new LogEffect(log, "2") { Applicable = false };
            var card = new SpecialCard("仮", 1, DeckType.Common, new CardEffect[] { new LogEffect(log, "1"), blocked });
            var match = MakeStarted(Fillers(10).Append(card), Fillers(10));
            var player = match.GetPlayer(PlayerSide.Player1);
            var before = Snapshot(player);

            var result = match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(Snapshot(player), Is.EqualTo(before));
            Assert.That(log, Is.Empty);
            Assert.That(card.CanApply(new CardContext(_piece1, _board)), Is.False);
        }

        [Test]
        public void 部品のない特殊カードは作れない()
        {
            Assert.Throws<ArgumentNullException>(() => new SpecialCard("仮", 1, DeckType.Common, null));
            Assert.Throws<ArgumentException>(() => new SpecialCard("仮", 1, DeckType.Common, new CardEffect[0]));
            Assert.Throws<ArgumentException>(() => new SpecialCard("仮", 1, DeckType.Common, new CardEffect[] { new NoOpEffect(), null }));
        }

        [Test]
        public void 部品の使えるかの確かめにnullを渡すと例外()
        {
            Assert.Throws<ArgumentNullException>(() => new NoOpEffect().CanApply(null));
        }

        // ---- 場面 ----

        [Test]
        public void 試合の場面は使ったカード_両者の状態_盤を持ち_行き先は既定でなし()
        {
            var match = MakeStarted(Fillers(10), Fillers(10));
            var player = match.GetPlayer(PlayerSide.Player1);
            var opponent = match.GetPlayer(PlayerSide.Player2);

            var context = new CardContext(Filler, player, opponent, _board);

            Assert.That(context.Card, Is.SameAs(Filler));
            Assert.That(context.User, Is.SameAs(_piece1));
            Assert.That(context.Player, Is.SameAs(player));
            Assert.That(context.Opponent, Is.SameAs(opponent));
            Assert.That(context.Board, Is.SameAs(_board));
            Assert.That(context.Destination, Is.Null);
        }

        [Test]
        public void 試合の場面は行き先のマスを受け取れる()
        {
            // 移動補助カード (#109) は、カードが出す候補のマスから選んだ行き先を場面で受け取る (docs/decisions/0024)
            var match = MakeStarted(Fillers(10), Fillers(10));

            var context = new CardContext(Filler, match.GetPlayer(PlayerSide.Player1), match.GetPlayer(PlayerSide.Player2), _board,
                new BoardPosition(4, 1));

            Assert.That(context.Destination, Is.EqualTo(new BoardPosition(4, 1)));
        }

        [Test]
        public void 試合の場面はnullや同じプレイヤーどうしなら例外()
        {
            var match = MakeStarted(Fillers(10), Fillers(10));
            var player = match.GetPlayer(PlayerSide.Player1);
            var opponent = match.GetPlayer(PlayerSide.Player2);

            Assert.Throws<ArgumentNullException>(() => new CardContext(null, player, opponent, _board));
            Assert.Throws<ArgumentNullException>(() => new CardContext(Filler, null, opponent, _board));
            Assert.Throws<ArgumentNullException>(() => new CardContext(Filler, player, null, _board));
            Assert.Throws<ArgumentNullException>(() => new CardContext(Filler, player, opponent, null));
            Assert.Throws<ArgumentException>(() => new CardContext(Filler, player, player, _board));
        }

        [Test]
        public void 駒と盤だけの場面はカードとプレイヤーを持たない()
        {
            var match = MakeStarted(Fillers(10), Fillers(10));

            var context = new CardContext(_piece1, _board);

            Assert.That(context.Card, Is.Null);
            Assert.That(context.Player, Is.Null);
            Assert.That(context.Opponent, Is.Null);
            Assert.That(context.Destination, Is.Null);
        }

        [Test]
        public void 場面のカードと使うカードが違えば例外()
        {
            var match = MakeStarted(Fillers(10), Fillers(10));
            var other = new SpecialCard("別", 0, DeckType.Common, new CardEffect[] { new NoOpEffect() });
            var player = match.GetPlayer(PlayerSide.Player1);
            var context = new CardContext(other, player, match.GetPlayer(PlayerSide.Player2), _board);
            var pile = new DeckPile<Card>(new[] { Filler }, new Random(1));
            var cost = new TurnCost(new FixedCostSupply(5));
            cost.StartTurn(1);
            var cards = new PlayerCards<Card>(pile, cost, Config);
            cards.DrawFree(1);

            Assert.Throws<ArgumentException>(() => CardActions.TryUse(cards, Filler, context));
            Assert.That(cards.Hand, Does.Contain(Filler));
            Assert.That(cost.Remaining, Is.EqualTo(5));
        }

        // ---- 1回の手番に1枚だけ ----

        [Test]
        public void 手番に1枚だけの部品_同じ手番の2枚目は使えず_手札も捨て札もコストも変わらない()
        {
            var card = new SpecialCard("仮の一度きり", 1, DeckType.Common, new CardEffect[] { new OncePerTurnEffect(), new NoOpEffect() });
            var match = MakeStarted(Fillers(10).Append(card).Append(card), Fillers(10));
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));
            var before = Snapshot(player);

            var result = match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(result, Is.EqualTo(MatchActionResult.CannotApply));
            Assert.That(Snapshot(player), Is.EqualTo(before));
            Assert.That(player.Hand, Does.Contain(card));
            Assert.That(player.HasUsedThisTurn(card), Is.True);
        }

        [Test]
        public void 手番に1枚だけの部品_別のカードは同じ手番に使え_次の自分の手番には同じカードも使える()
        {
            var card = new SpecialCard("仮の一度きり", 0, DeckType.Common, new CardEffect[] { new OncePerTurnEffect() });
            var match = MakeStarted(Fillers(10).Append(card).Append(card), Fillers(10));
            var player = match.GetPlayer(PlayerSide.Player1);

            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));
            Assert.That(match.TryUseCard(PlayerSide.Player1, Filler), Is.EqualTo(MatchActionResult.Success));
            match.EndTurn(PlayerSide.Player1);
            match.EndTurn(PlayerSide.Player2);

            Assert.That(player.HasUsedThisTurn(card), Is.False);
            Assert.That(match.TryUseCard(PlayerSide.Player1, card), Is.EqualTo(MatchActionResult.Success));
        }

        [Test]
        public void 手番に1枚だけの部品は試合の外の場面では確かめられず例外()
        {
            var match = MakeStarted(Fillers(10), Fillers(10));

            Assert.Throws<InvalidOperationException>(() => new OncePerTurnEffect().CanApply(new CardContext(_piece1, _board)));
        }

        // ---- 効果で引く ----

        [Test]
        public void 引く部品は指定の枚数だけ引き_手札の上限で止まる()
        {
            var draw = new SpecialCard("仮のドロー", 0, DeckType.Common, new CardEffect[] { new DrawEffect(2) });
            var drawMany = new SpecialCard("仮の大ドロー", 0, DeckType.Common, new CardEffect[] { new DrawEffect(9) });
            var match = MakeStarted(Fillers(10).Append(drawMany).Append(draw), Fillers(10));
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, draw);
            Assert.That(player.Hand.Count, Is.EqualTo(4));

            match.TryUseCard(PlayerSide.Player1, drawMany);
            Assert.That(player.Hand.Count, Is.EqualTo(Config.HandLimit));
        }

        [Test]
        public void 引く部品の枚数が1未満なら例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DrawEffect(0));
        }

        [Test]
        public void 効果で引いてもドローのコストを払わず_手番のドローの回数にも数えない()
        {
            var draw = new SpecialCard("仮のドロー", 0, DeckType.Common, new CardEffect[] { new DrawEffect(2) });
            var match = MakeStarted(Fillers(10).Append(draw), Fillers(10), cost: 5);
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, draw);

            Assert.That(player.RemainingCost, Is.EqualTo(5));
            Assert.That(player.NextDrawCost, Is.EqualTo(Config.FirstDrawCost));
            Assert.That(match.TryDraw(PlayerSide.Player1), Is.EqualTo(MatchActionResult.Success));
            Assert.That(player.RemainingCost, Is.EqualTo(5 - Config.FirstDrawCost));
        }

        [Test]
        public void 効果で引くとき山札が空なら捨て札を切り直して引く()
        {
            var draw = new SpecialCard("仮のドロー", 0, DeckType.Common, new CardEffect[] { new DrawEffect(2) });
            // 1P の山札は 4 枚 3 枚配ると残りは 1 枚
            var match = MakeStarted(new[] { Filler, Filler, Filler, draw }, Fillers(10));
            var player = match.GetPlayer(PlayerSide.Player1);

            match.TryUseCard(PlayerSide.Player1, draw);

            // 山札の 1 枚を引いたあと、山札が空なので捨て札 (使ったカード) を切り直して 2 枚目を引く
            Assert.That(player.Hand.Count, Is.EqualTo(4));
            Assert.That(player.Hand, Does.Contain(draw));
            Assert.That(player.DeckCount, Is.EqualTo(0));
            Assert.That(player.DiscardCount, Is.EqualTo(0));
        }

        // ---- コストと体力 ----

        [Test]
        public void コストを足す部品はこの手番の残りを増やす()
        {
            var card = new SpecialCard("仮", 1, DeckType.Common, new CardEffect[] { new AddTurnCostEffect(3) });
            var match = MakeStarted(Fillers(10).Append(card), Fillers(10), cost: 2);

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(match.GetPlayer(PlayerSide.Player1).RemainingCost, Is.EqualTo(2 - 1 + 3));
        }

        [Test]
        public void 自分にダメージの部品は使った駒の体力を減らす()
        {
            var card = new SpecialCard("仮", 0, DeckType.Common, new CardEffect[] { new SelfDamageEffect(4) });
            var match = MakeStarted(Fillers(10).Append(card), Fillers(10));

            match.TryUseCard(PlayerSide.Player1, card);

            Assert.That(_piece1.Health.Current, Is.EqualTo(Config.MaxHealth - 4));
            Assert.That(_piece2.Health.Current, Is.EqualTo(Config.MaxHealth));
        }

        [Test]
        public void 量が1未満の部品は作れない()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AddTurnCostEffect(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SelfDamageEffect(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealEffect(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CatchUpHandEffect(0));
        }

        [Test]
        public void 部品は量を読める()
        {
            Assert.That(new DrawEffect(2).Count, Is.EqualTo(2));
            Assert.That(new AddTurnCostEffect(3).Amount, Is.EqualTo(3));
            Assert.That(new SelfDamageEffect(4).Amount, Is.EqualTo(4));
            Assert.That(new HealEffect(5).Amount, Is.EqualTo(5));
            Assert.That(new CatchUpHandEffect(2).MaxCount, Is.EqualTo(2));
        }

        // ---- 既存のカードも部品の並びで表す ----

        [Test]
        public void 回復カードと攻撃カードも部品の並びを持つ()
        {
            var heal = new HealCard("仮の回復", 1, DeckType.Common, 3);
            var range = new AbsoluteRange(new BoardPosition[0]);
            var attack = new AttackCard("仮の攻撃", 1, DeckType.Common, range, 2, true);

            Assert.That(heal.Effects.Count, Is.EqualTo(1));
            Assert.That(heal.Effects[0], Is.InstanceOf<HealEffect>());
            Assert.That(((HealEffect)heal.Effects[0]).Amount, Is.EqualTo(3));
            Assert.That(attack.Effects.Count, Is.EqualTo(1));
            var attackEffect = (AttackEffect)attack.Effects[0];
            Assert.That(attackEffect.Range, Is.SameAs(range));
            Assert.That(attackEffect.Damage, Is.InstanceOf<FixedDamage>());
            Assert.That(((FixedDamage)attackEffect.Damage).Amount, Is.EqualTo(2));
            Assert.That(attackEffect.FriendlyFire, Is.True);
        }

        [Test]
        public void 試合から攻撃カードを使うと範囲の相手の駒にダメージを与える()
        {
            // 2P の駒は (3, 7) 1P の駒 (3, 0) から見た位置によらない絶対範囲で当てる
            var attack = new AttackCard("仮の攻撃", 1, DeckType.Common, new AbsoluteRange(new[] { new BoardPosition(3, 7) }), 3, false);
            var match = MakeStarted(Fillers(10).Append(attack), Fillers(10));

            Assert.That(match.TryUseCard(PlayerSide.Player1, attack), Is.EqualTo(MatchActionResult.Success));

            Assert.That(_piece2.Health.Current, Is.EqualTo(Config.MaxHealth - 3));
        }
    }
}
