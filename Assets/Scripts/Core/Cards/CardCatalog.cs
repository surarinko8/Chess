using System;
using System.Collections.Generic;

namespace Chess.Core.Cards
{
    /// <summary>
    /// カードの ID (docs/design/game-design.md「カード一覧」の ID) からカードを引く一覧 (#107)
    /// カードの定義はここ 1 か所で作り、同じ ID には同じインスタンスを返す (docs/decisions/0018 の 3-A、デッキの検査は参照で数える)
    /// カードは作った後に変わらないので、試合やデッキをまたいで共有してよい コスト・ダメージ・回復量は仕様書の一覧の値 (目安、Q-03 が決まってから調整)
    /// 入れたカードは、効果の部品 (docs/decisions/0024) が揃っているものだけ 攻撃・移動補助・しばらく続く効果のカードは #108〜#110 で足す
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
            };
        }
    }
}
