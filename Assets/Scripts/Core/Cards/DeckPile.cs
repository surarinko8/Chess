using System;
using System.Collections.Generic;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 山札と捨て札のひとまとまり (docs/design/game-design.md「デッキと手札」)。
    /// カードの型に依存しないようジェネリックにしている (#21 のカード基底と衝突させないため)。
    /// 山札が切れたら捨て札をシャッフルして山札に戻す。乱数は注入する。
    /// </summary>
    /// <typeparam name="TCard">カードの型。</typeparam>
    public sealed class DeckPile<TCard>
    {
        /// <summary>山札。末尾が一番上。</summary>
        private readonly List<TCard> _deck;

        /// <summary>捨て札。</summary>
        private readonly List<TCard> _discard = new List<TCard>();

        /// <summary>シャッフルに使う乱数。</summary>
        private readonly Random _random;

        /// <summary>山札の残り枚数。</summary>
        public int DeckCount => _deck.Count;

        /// <summary>捨て札の枚数。</summary>
        public int DiscardCount => _discard.Count;

        /// <summary>引けるカードが山札にも捨て札にもあるか。</summary>
        public bool HasCards => _deck.Count > 0 || _discard.Count > 0;

        /// <summary>山札の並びを指定して作る。最初のシャッフルは呼び出し側が <see cref="Shuffle"/> で行う。</summary>
        /// <param name="cards">山札のカード。先頭が一番下、末尾が一番上。</param>
        /// <param name="random">シャッフルに使う乱数 (テストではシード固定)。</param>
        /// <exception cref="ArgumentNullException">引数が null のとき。</exception>
        public DeckPile(IEnumerable<TCard> cards, Random random)
        {
            if (cards == null)
            {
                throw new ArgumentNullException(nameof(cards));
            }
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _deck = new List<TCard>(cards);
        }

        /// <summary>山札をシャッフルする。</summary>
        public void Shuffle()
        {
            ShuffleList(_deck);
        }

        /// <summary>
        /// 山札の一番上を取り出す。山札が空なら先に捨て札をシャッフルして山札に戻す。
        /// </summary>
        /// <param name="card">取り出したカード。</param>
        /// <returns>引けたら true。山札も捨て札も空なら false。</returns>
        public bool TryTakeTop(out TCard card)
        {
            if (_deck.Count == 0)
            {
                RecycleDiscard();
            }
            if (_deck.Count == 0)
            {
                card = default;
                return false;
            }
            var last = _deck.Count - 1;
            card = _deck[last];
            _deck.RemoveAt(last);
            return true;
        }

        /// <summary>カードを捨て札に置く。</summary>
        /// <param name="card">捨てるカード。</param>
        public void AddToDiscard(TCard card)
        {
            _discard.Add(card);
        }

        /// <summary>捨て札をシャッフルして山札に戻す。捨て札は空になる。</summary>
        private void RecycleDiscard()
        {
            if (_discard.Count == 0)
            {
                return;
            }
            // 捨て札の並び (使った順) をそのまま次の山札にすると先が読めるので、戻すときにシャッフルする。
            ShuffleList(_discard);
            _deck.AddRange(_discard);
            _discard.Clear();
        }

        /// <summary>Fisher-Yates 法でリストをシャッフルする。</summary>
        /// <param name="list">シャッフルするリスト。</param>
        private void ShuffleList(List<TCard> list)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = _random.Next(i + 1);
                var tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
