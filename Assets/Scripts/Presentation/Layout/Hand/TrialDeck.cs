using System;
using System.Collections.Generic;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 開発用の交互操作で使う仮の山札の組み方 (Issue #26 のユーザーの判断)
    /// デッキの組み方は仕様にないので、選んだ駒のデッキタイプと共通の、カタログ (<see cref="CardCatalog"/>) にあるカードを
    /// 同じカードの上限 (<see cref="GameConfig.MaxCopiesPerCard"/>) の枚数ずつ、デッキの枚数 (<see cref="GameConfig.DeckSize"/>) まで入れる 駒のデッキタイプのカードが先
    /// 種類が足りない駒はデッキの枚数に届かない デッキを組む仕組みができたら差し替える
    /// UnityEngine を使わないので、Tools/Presentation.Layout.Tests で Unity を起動せずにテストできる (docs/decisions/0010)
    /// </summary>
    public static class TrialDeck
    {
        /// <summary>仮の山札のカードを並べて返す 並びは駒のデッキタイプ、共通の順で、それぞれの中は ID の順 シャッフルは試合が始まるときに行う</summary>
        /// <param name="kind">デッキの持ち主の駒の種類</param>
        /// <param name="config">枚数の設定</param>
        /// <returns>山札のカード 同じカードは同じインスタンス (docs/decisions/0018)</returns>
        /// <exception cref="ArgumentNullException"><paramref name="config"/> が null のとき</exception>
        public static List<Card> Create(PieceKind kind, GameConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            // カタログの ID の並びは辞書の順で決まりがないので、同じ駒なら同じ山札になるよう ID の順に並べる
            var ids = new List<string>(CardCatalog.Ids);
            ids.Sort(StringComparer.Ordinal);
            var deck = new List<Card>(config.DeckSize);
            // 種類が多くてデッキに入りきらないときに駒のデッキらしさが残るよう、駒のデッキタイプのカードを先に入れ、残りを共通のカードで埋める
            AddCards(deck, ids, kind.ToDeckType(), config);
            AddCards(deck, ids, DeckType.Common, config);
            return deck;
        }

        /// <summary>デッキタイプが同じカードを、上限の枚数ずつデッキの枚数まで足す</summary>
        /// <param name="deck">足す先</param>
        /// <param name="ids">カードの ID (並べたい順)</param>
        /// <param name="deckType">足すカードのデッキタイプ</param>
        /// <param name="config">枚数の設定</param>
        private static void AddCards(List<Card> deck, List<string> ids, DeckType deckType, GameConfig config)
        {
            foreach (string id in ids)
            {
                Card card = CardCatalog.Get(id);
                if (card.DeckType != deckType) continue;
                for (int copy = 0; copy < config.MaxCopiesPerCard && deck.Count < config.DeckSize; copy++)
                {
                    deck.Add(card);
                }
            }
        }
    }
}
