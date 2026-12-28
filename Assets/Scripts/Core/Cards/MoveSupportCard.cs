namespace Chess.Core.Cards
{
    /// <summary>
    /// 移動補助カードの中間クラス (docs/design/game-design.md「カードの種類」の移動補助、docs/decisions/0018)。
    /// 種類は <see cref="CardKind.MoveSupport"/> に決まる。具体的な効果は各駒のカード (#13) で決める。
    /// </summary>
    public abstract class MoveSupportCard : Card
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
    }
}
