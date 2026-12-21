namespace Chess.Core.Pieces
{
    /// <summary>
    /// 駒の種類 (docs/design/game-design.md の「駒とデッキタイプ」)。
    /// 種類ごとに違うのはデッキタイプだけで、移動や体力は共通。
    /// docs/decisions/0007 により、名前は素材のモデル (chess.blend) のオブジェクト名と一致させ、
    /// 表示 (#24) で名前から対応付けられるようにする。
    /// </summary>
    public enum PieceKind
    {
        /// <summary>ポーン (兵隊)。デッキタイプはコンボ。</summary>
        Pawn,

        /// <summary>ナイト (騎士)。デッキタイプはミッドレンジ。</summary>
        Knight,

        /// <summary>ビショップ (僧侶)。デッキタイプはコントロール。</summary>
        Bishop,

        /// <summary>ルーク (戦車)。デッキタイプはアグロ。</summary>
        Rook,

        /// <summary>クイーン (女王)。デッキタイプは妨害寄りのコントロール (相手の移動やドローを邪魔する)。</summary>
        Queen,

        /// <summary>キング (王様)。デッキタイプはランプ。</summary>
        King,
    }
}
