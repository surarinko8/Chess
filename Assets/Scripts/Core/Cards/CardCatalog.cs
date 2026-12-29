using System;
using System.Collections.Generic;

namespace Chess.Core.Cards
{
    /// <summary>
    /// カードの ID (docs/design/game-design.md「カード一覧」の ID) からカードを引く一覧 (#107)
    /// カードの定義はここ 1 か所で作り、同じ ID には同じインスタンスを返す (docs/decisions/0018 の 3-A、デッキの検査は参照で数える)
    /// カードは作った後に変わらないので、試合やデッキをまたいで共有してよい コスト・ダメージ・回復量は仕様書の一覧の値 (目安、Q-03 が決まってから調整)
    /// 入れたカードは、効果の部品 (docs/decisions/0024) が揃っているものだけ 攻撃カードは #108 で 16 枚入れた 移動補助・しばらく続く効果のカードは #109、#110 で足す
    /// </summary>
    public static class CardCatalog
    {
        /// <summary>村の井戸 (共通・回復・コスト 1) 自分の駒の体力を 2 回復 (上限 20)</summary>
        public const string CommonVillageWell = "common-village-well";

        /// <summary>王の祝宴 (キング・特殊・コスト 6) 手札が上限の 5 枚になるまで引く</summary>
        public const string KingPavilion = "king-pavilion";

        /// <summary>狼煙台 (ルーク・特殊・コスト 0) この手番に使えるコスト +2、自分の駒に 2 ダメージ、1 回の手番に 1 枚だけ</summary>
        public const string RookBeacon = "rook-beacon";

        /// <summary>公平の天秤 (共通・特殊・コスト 2) 手札が相手より少なければ同じ枚数まで引く (最大 2 枚、上限 5 枚)</summary>
        public const string CommonBalanceScale = "common-balance-scale";

        /// <summary>分かれ道の蹄 (ナイト・攻撃・コスト 2) L 字のうち前寄りの 4 マスにダメージ 4</summary>
        public const string KnightForkRoad = "knight-fork-road";

        /// <summary>跳躍の突撃 (ナイト・攻撃・コスト 3) L 字の 8 マスにダメージ 3</summary>
        public const string KnightLeapingCharge = "knight-leaping-charge";

        /// <summary>一騎討ちの槍 (ナイト・攻撃・コスト 3) 前方へ 2 マス先の 1 マスにダメージ 5</summary>
        public const string KnightJoust = "knight-joust";

        /// <summary>風車への突撃 (ナイト・攻撃・コスト 4) 卍の形の 12 マスにダメージ 2、この手番に自分の駒が移動していれば +2</summary>
        public const string KnightWindmill = "knight-windmill";

        /// <summary>斜光の裁き (ビショップ・攻撃・コスト 3) 斜め 4 方向の盤の端までにダメージ 2</summary>
        public const string BishopDiagonalLight = "bishop-diagonal-light";

        /// <summary>祈りの灯火 (ビショップ・攻撃・コスト 3) 斜め隣の 4 マスにダメージ 2、敵の駒に当たったら自分の駒の体力を 2 回復 (上限 20)</summary>
        public const string BishopCandleVigil = "bishop-candle-vigil";

        /// <summary>矢狭間の斉射 (ルーク・攻撃・コスト 1) 左右へ 2 マスずつ (4 マス) にダメージ 2</summary>
        public const string RookArrowSlits = "rook-arrow-slits";

        /// <summary>破城槌 (ルーク・攻撃・コスト 2) 前方の縦一列の盤の端までにダメージ 3</summary>
        public const string RookBatteringRam = "rook-battering-ram";

        /// <summary>投石機 (ルーク・攻撃・コスト 3) 盤の中央の縦 2 列にダメージ 3、自分の駒がいれば自分にも当たる</summary>
        public const string RookTrebuchet = "rook-trebuchet";

        /// <summary>火矢の雨 (ルーク・攻撃・コスト 4) 上下左右の盤の端までにダメージ 4</summary>
        public const string RookFireVolley = "rook-fire-volley";

        /// <summary>鏡の閃光 (クイーン・攻撃・コスト 4) 縦・横・斜めの 8 方向に 2 マスずつ (16 マス) にダメージ 2</summary>
        public const string QueenMirrorFlash = "queen-mirror-flash";

        /// <summary>黄金の日蝕 (キング・攻撃・コスト 5) 自分の駒を中心とする 5×5 (自分のマスを除く 24 マス) にダメージ 5</summary>
        public const string KingEclipse = "king-eclipse";

        /// <summary>大軍の号令 (キング・攻撃・コスト 7) 自分から見て奥の半分 (32 マス) にダメージ 4、自分の駒がいれば自分にも当たる</summary>
        public const string KingGrandArmy = "king-grand-army";

        /// <summary>祝祭の花火 (キング・攻撃・コスト 7) 盤のすべてのマスにダメージ 5、自分の駒にも当たる</summary>
        public const string KingFireworks = "king-fireworks";

        /// <summary>転がる丸太 (共通・攻撃・コスト 2) 前方 2 マス目の横一列 (8 マス) にダメージ 2</summary>
        public const string CommonLogs = "common-logs";

        /// <summary>つむじ風 (共通・攻撃・コスト 2) 2 マス離れた輪 (5×5 の外側の 16 マス) にダメージ 2</summary>
        public const string CommonWhirlwind = "common-whirlwind";

        /// <summary>ID からカードへの対応 型の初期化で 1 度だけ作り、以後は変えない</summary>
        private static readonly Dictionary<string, Card> CardsById = CreateCards();

        /// <summary>入っているカードの ID の一覧</summary>
        public static IReadOnlyCollection<string> Ids => CardsById.Keys;

        /// <summary>ID のカードを引く</summary>
        /// <param name="id">カードの ID</param>
        /// <param name="card">見つかったカード 見つからなければ null</param>
        /// <returns>見つかれば true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> が null のとき</exception>
        public static bool TryGet(string id, out Card card)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }
            return CardsById.TryGetValue(id, out card);
        }

        /// <summary>ID のカードを返す</summary>
        /// <param name="id">カードの ID</param>
        /// <returns>カード 同じ ID なら同じインスタンス</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> が null のとき</exception>
        /// <exception cref="KeyNotFoundException">知らない ID のとき</exception>
        public static Card Get(string id)
        {
            if (!TryGet(id, out var card))
            {
                throw new KeyNotFoundException("カタログにないカードの ID: " + id);
            }
            return card;
        }

        /// <summary>仕様書の「カード一覧」の値でカードを作る</summary>
        /// <returns>ID からカードへの対応</returns>
        private static Dictionary<string, Card> CreateCards()
        {
            return new Dictionary<string, Card>
            {
                [CommonVillageWell] = new HealCard("村の井戸", 1, DeckType.Common, 2),
                [KingPavilion] = new SpecialCard("王の祝宴", 6, DeckType.King, new CardEffect[] { new FillHandEffect() }),
                // 1 回の手番に 1 枚だけの条件を先頭に置き、使えないときにほかの部品の確かめをしなくて済むようにする
                [RookBeacon] = new SpecialCard("狼煙台", 0, DeckType.Rook, new CardEffect[]
                {
                    new OncePerTurnEffect(), new AddTurnCostEffect(2), new SelfDamageEffect(2),
                }),
                [CommonBalanceScale] = new SpecialCard("公平の天秤", 2, DeckType.Common, new CardEffect[] { new CatchUpHandEffect(2) }),

                // 攻撃カード (#108) 自分にも当たる (friendlyFire が true) のは、投石機・大軍の号令・祝祭の花火だけ
                [KnightForkRoad] = new AttackCard("分かれ道の蹄", 2, DeckType.Knight, RangeShapes.KnightForward(), 4, false),
                [KnightLeapingCharge] = new AttackCard("跳躍の突撃", 3, DeckType.Knight, RangeShapes.KnightMoves(), 3, false),
                [KnightJoust] = new AttackCard("一騎討ちの槍", 3, DeckType.Knight, RangeShapes.ForwardSquare(2), 5, false),
                [KnightWindmill] = new AttackCard("風車への突撃", 4, DeckType.Knight, RangeShapes.Pinwheel(),
                    new BonusDamage(new FixedDamage(2), new MovedThisTurnCondition(), 2), false),
                [BishopDiagonalLight] = new AttackCard("斜光の裁き", 3, DeckType.Bishop, RangeShapes.DiagonalLines(), 2, false),
                // 回復は攻撃のあとに並べ、攻撃の部品が書いた「敵に当たったか」を読む (docs/decisions/0026)
                [BishopCandleVigil] = new AttackCard("祈りの灯火", 3, DeckType.Bishop, RangeShapes.DiagonalNeighbors(), new FixedDamage(2), false,
                    new CardEffect[] { new ConditionalEffect(new HitEnemyCondition(), new HealEffect(2)) }),
                [RookArrowSlits] = new AttackCard("矢狭間の斉射", 1, DeckType.Rook, RangeShapes.Sideways(2), 2, false),
                [RookBatteringRam] = new AttackCard("破城槌", 2, DeckType.Rook, RangeShapes.ForwardLine(), 3, false),
                [RookTrebuchet] = new AttackCard("投石機", 3, DeckType.Rook, RangeShapes.CenterColumns(), 3, true),
                [RookFireVolley] = new AttackCard("火矢の雨", 4, DeckType.Rook, RangeShapes.OrthogonalLines(), 4, false),
                [QueenMirrorFlash] = new AttackCard("鏡の閃光", 4, DeckType.Queen, RangeShapes.EightDirections(2), 2, false),
                [KingEclipse] = new AttackCard("黄金の日蝕", 5, DeckType.King, RangeShapes.SquareAround(2), 5, false),
                [KingGrandArmy] = new AttackCard("大軍の号令", 7, DeckType.King, RangeShapes.FarHalf(), 4, true),
                [KingFireworks] = new AttackCard("祝祭の花火", 7, DeckType.King, RangeShapes.WholeBoard(), 5, true),
                [CommonLogs] = new AttackCard("転がる丸太", 2, DeckType.Common, RangeShapes.ForwardRow(2), 2, false),
                [CommonWhirlwind] = new AttackCard("つむじ風", 2, DeckType.Common, RangeShapes.Ring(2), 2, false),
            };
        }
    }
}
