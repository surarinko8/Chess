namespace Chess.Core.Cards
{
    /// <summary>
    /// カードの効果の種類 (docs/design/game-design.md「カードの種類」)。
    /// docs/decisions/0018 により、すべてのカードが継承する基底 (<see cref="Card"/>) の共通の項目として持つ。
    /// </summary>
    public enum CardKind
    {
        /// <summary>攻撃。カードごとに決められたマスへ攻撃する (範囲の判定は #22)。</summary>
        Attack,

        /// <summary>移動補助。通常の移動を補う。</summary>
        MoveSupport,

        /// <summary>回復。駒の体力を回復する。</summary>
        Heal,

        /// <summary>特殊。上記以外の効果。</summary>
        Special,
    }
}
