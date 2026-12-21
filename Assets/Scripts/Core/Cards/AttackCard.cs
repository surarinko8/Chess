namespace Chess.Core.Cards
{
    /// <summary>
    /// 攻撃カードの中間クラス (docs/design/game-design.md「カードの種類」の攻撃、docs/decisions/0018)。種類は <see cref="CardKind.Attack"/> に決まる。
    /// カードごとに決められたマスへ攻撃する。範囲 (駒からの相対位置と盤の絶対位置) とダメージは #22 でここに足す。
    /// </summary>
    public abstract class AttackCard : Card
    {
        /// <summary>種類を攻撃にして作る。</summary>
        /// <param name="name">名前。</param>
        /// <param name="cost">使うときのコスト。0 以上。</param>
        /// <param name="deckType">デッキタイプ。</param>
        protected AttackCard(string name, int cost, DeckType deckType)
            : base(name, CardKind.Attack, cost, deckType)
        {
        }
    }
}
