using System;
using System.Collections.Generic;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 移動補助カードの中間クラス (docs/design/game-design.md「カードの種類」の移動補助、docs/decisions/0018)。
    /// 種類は <see cref="CardKind.MoveSupport"/> に決まる
    /// 効果は部品の並びで表し、具体的なカードは部品を並べたこのクラスのインスタンスとして作る (docs/decisions/0024、カタログは CardCatalog、#109)
    /// 駒を動かす部品 (<see cref="MoveEffect"/>) を持つカードは、候補のマス (<see cref="Card.GetDestinations"/>) から選んだ行き先を付けて使う (docs/decisions/0024 の 3-A)
    /// </summary>
    public class MoveSupportCard : Card
    {
        /// <summary>
        /// 種類を移動補助にして作る。
        /// 部品の並びは空になるので、このコンストラクタを使うときは Apply を上書きする
        /// </summary>
        /// <param name="name">名前。</param>
        /// <param name="cost">使うときのコスト。0 以上。</param>
        /// <param name="deckType">デッキタイプ。</param>
        protected MoveSupportCard(string name, int cost, DeckType deckType)
            : base(name, CardKind.MoveSupport, cost, deckType)
        {
        }

        /// <summary>効果の部品を並べた移動補助カードを作る</summary>
        /// <param name="name">名前</param>
        /// <param name="cost">使うときのコスト 0 以上</param>
        /// <param name="deckType">デッキタイプ</param>
        /// <param name="effects">効果の部品の並び 1 つ以上</param>
        /// <exception cref="ArgumentNullException"><paramref name="effects"/> が null のとき (ほかは <see cref="Card"/> と同じ)</exception>
        /// <exception cref="ArgumentException"><paramref name="effects"/> が空か null を含むとき (ほかは <see cref="Card"/> と同じ)</exception>
        public MoveSupportCard(string name, int cost, DeckType deckType, IEnumerable<CardEffect> effects)
            : base(name, CardKind.MoveSupport, cost, deckType, effects)
        {
            // 効果を上書きしないインスタンスで部品がないと、使っても何も起きないカードになるので作らせない (特殊カードと同じ)
            if (Effects.Count == 0)
            {
                throw new ArgumentException("移動補助カードには効果の部品が 1 つ以上要る", nameof(effects));
            }
        }
    }
}
