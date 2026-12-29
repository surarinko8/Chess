using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 手札のカードを使う入り口 (docs/design/game-design.md「デッキと手札」「カードの種類」、docs/decisions/0018)。
    /// 手札・コスト (PlayerCards) とカードの効果を組み合わせる。docs/decisions/0008 の TurnActions と同じく、
    /// 手札もカードもお互いの手順を知らないまま、この静的クラスが順番を決める。
    /// </summary>
    public static class CardActions
    {
        /// <summary>
        /// 手札のカードを使う。順番は「効果を与えられるか確かめる → コストを払って捨て札に置く → 効果を与える」(#21 で決定)。
        /// 効果を与えられないとき・手札にないとき・コストが足りないときは、手札・捨て札・コストを変えず、効果も与えない。
        /// 行き先を使うカード (<see cref="Card.UsesDestination"/>) に場面の行き先がないときと、使わないカードに行き先があるときも、効果を与えられないとして扱う (#109)
        /// </summary>
        /// <typeparam name="TCard">手札のカードの型。ジェネリックにしているのは、カードの型を引数に持つ呼び出し側
        /// (#23 の Match&lt;TCard&gt; など) が where TCard : Card を付けるだけで呼べるようにするため。</typeparam>
        /// <param name="cards">使うプレイヤーの手札とコスト。</param>
        /// <param name="card">使うカード。</param>
        /// <param name="context">使う場面。</param>
        /// <returns>結果。</returns>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき。</exception>
        /// <exception cref="ArgumentException">場面が使うカード (<see cref="CardContext.Card"/>) を持ち、それが <paramref name="card"/> と違うとき</exception>
        public static PlayResult TryUse<TCard>(PlayerCards<TCard> cards, TCard card, CardContext context)
            where TCard : Card
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            return TryUseWithCost(cards, card, context, card.Cost);
        }

        /// <summary>
        /// 払うコストを指定して手番のカードを使う 順番と失敗したときに何も変えないことは <see cref="TryUse"/> と同じ
        /// 試合がカード使用時の処理で変えたコストを払うために使う (docs/decisions/0025)
        /// </summary>
        /// <typeparam name="TCard">手札のカードの型</typeparam>
        /// <param name="cards">使うプレイヤーの手札とコスト</param>
        /// <param name="card">使うカード</param>
        /// <param name="context">使う場面</param>
        /// <param name="cost">払うコスト 0 以上</param>
        /// <returns>結果</returns>
        /// <exception cref="ArgumentNullException">引数のいずれかが null のとき</exception>
        /// <exception cref="ArgumentException">場面が使うカード (<see cref="CardContext.Card"/>) を持ち、それが <paramref name="card"/> と違うとき</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="cost"/> が負のとき</exception>
        public static PlayResult TryUseWithCost<TCard>(PlayerCards<TCard> cards, TCard card, CardContext context, int cost)
            where TCard : Card
        {
            if (cards == null) throw new ArgumentNullException(nameof(cards));
            if (card == null) throw new ArgumentNullException(nameof(card));
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost), cost, "コストは 0 以上");
            // 「1回の手番に1枚だけ」などの部品は場面のカードで確かめるので、使うカードと食い違うと別のカードを確かめてしまう
            if (context.Card != null && !ReferenceEquals(context.Card, card))
            {
                throw new ArgumentException("場面のカードと使うカードが違う", nameof(context));
            }

            // 行き先を使うカードは行き先を付けて、使わないカードは付けずに使う (docs/decisions/0024 の 3-A、#109)
            // 行き先を選ぶ前の場面でも CanApply は「候補があるか」で true になるので、ここで行き先の有無を先に見る
            if (card.UsesDestination != context.Destination.HasValue)
            {
                return PlayResult.CannotApply;
            }
            // 効果を与えられるかを先に確かめる。払った後に与えられないと分かると、コストと手札を元に戻す処理が要るため。
            if (!card.CanApply(context))
            {
                return PlayResult.CannotApply;
            }
            var played = cards.TryPlay(card, cost);
            if (played != PlayResult.Success)
            {
                return played;
            }
            // 捨て札に置いてから効果を与える。ドローする効果などで、使ったカードの分だけ手札が空いた状態にするため (#21 で決定)。
            // 使うあいだの記録は、同じ場面で使い直したときに前の結果が残らないよう、効果を与える直前に消す (docs/decisions/0026)
            context.ClearRecord();
            card.Apply(context);
            return PlayResult.Success;
        }
    }
}
