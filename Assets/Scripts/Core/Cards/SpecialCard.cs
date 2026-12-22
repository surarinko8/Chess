namespace Chess.Core.Cards
{
    /// <summary>
    /// 特殊カードの中間クラス (docs/design/game-design.md「カードの種類」の特殊、docs/decisions/0018)。
    /// 種類は <see cref="CardKind.Special"/> に決まる。攻撃・移動補助・回復以外の効果を、各駒のカード (#13) で書く。
    /// </summary>
    public abstract class SpecialCard : Card
    {
        /// <summary>種類を特殊にして作る。</summary>
        /// <param name="name">名前。</param>
        /// <param name="cost">使うときのコスト。0 以上。</param>
        /// <param name="deckType">デッキタイプ。</param>
        protected SpecialCard(string name, int cost, DeckType deckType)
            : base(name, CardKind.Special, cost, deckType)
        {
        }
    }
}
