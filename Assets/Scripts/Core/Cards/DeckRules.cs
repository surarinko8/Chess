using System;
using System.Collections.Generic;
using Chess.Core.Config;

namespace Chess.Core.Cards
{
    /// <summary>
    /// デッキの組み方の検査 (デッキ枚数と同じカードの上限。docs/design/game-design.md「デッキと手札」、#10)。
    /// </summary>
    public static class DeckRules
    {
        /// <summary>デッキが決まりを満たすか調べる。同じカードかどうかは <see cref="EqualityComparer{T}.Default"/> で比べる。
        /// そのため参照型のカードでは、同じカードに同じインスタンスを使うか、Equals と GetHashCode を実装する必要がある (#21 で決める)。</summary>
        /// <typeparam name="TCard">カードの型。</typeparam>
        /// <param name="cards">デッキのカード。</param>
        /// <param name="config">枚数の設定。</param>
        /// <returns>枚数が <see cref="GameConfig.DeckSize"/> で、どのカードも <see cref="GameConfig.MaxCopiesPerCard"/> 枚以下なら true。</returns>
        /// <exception cref="ArgumentNullException">引数が null のとき。</exception>
        public static bool IsValid<TCard>(IReadOnlyCollection<TCard> cards, GameConfig config)
        {
            if (cards == null)
            {
                throw new ArgumentNullException(nameof(cards));
            }
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            if (cards.Count != config.DeckSize)
            {
                return false;
            }
            var counts = new Dictionary<TCard, int>();
            foreach (var card in cards)
            {
                counts.TryGetValue(card, out var n);
                if (n + 1 > config.MaxCopiesPerCard)
                {
                    return false;
                }
                counts[card] = n + 1;
            }
            return true;
        }
    }
}
