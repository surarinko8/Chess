namespace Chess.Core.Cards
{
    /// <summary>
    /// カードがどの駒のデッキに入れられるか (docs/design/game-design.md「駒とデッキタイプ」)。
    /// docs/decisions/0018 により、各駒 (<see cref="Pieces.PieceKind"/>) のタイプに加えて、
    /// どの駒のデッキでも使える <see cref="Common"/> を持つ。
    /// 仕様の表の「コンボ」「アグロ」などは各駒のデッキの戦い方で、ここでは駒そのもので区別する。
    /// </summary>
    public enum DeckType
    {
        /// <summary>ポーンのデッキ (コンボ)。</summary>
        Pawn,

        /// <summary>ナイトのデッキ (ミッドレンジ)。</summary>
        Knight,

        /// <summary>ビショップのデッキ (コントロール)。</summary>
        Bishop,

        /// <summary>ルークのデッキ (アグロ)。</summary>
        Rook,

        /// <summary>クイーンのデッキ (妨害寄りのコントロール)。</summary>
        Queen,

        /// <summary>キングのデッキ (ランプ)。</summary>
        King,

        /// <summary>共通。どの駒のデッキでも使える。</summary>
        Common,
    }
}
