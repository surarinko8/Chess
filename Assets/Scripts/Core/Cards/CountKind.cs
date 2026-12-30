namespace Chess.Core.Cards
{
    /// <summary>
    /// ダメージの量に使う、試合の中で数えた値の種類 (数えた値と同じダメージの決め方 <see cref="CountDamage"/> が読む、#120)
    /// 値はプレイヤーの状態の欄に持ち、既定のタイミングの処理が数える (docs/decisions/0025)
    /// </summary>
    public enum CountKind
    {
        /// <summary>この試合で使った人の駒が斜め前に 1 マス動いた回数 (<see cref="CardPlayer.ForwardDiagonalSteps"/>、行軍の刻み目)</summary>
        ForwardDiagonalSteps,

        /// <summary>この試合で使った人の駒が回復した回数 (<see cref="CardPlayer.HealCount"/>、祈りの数珠)</summary>
        HealCount,

        /// <summary>直前の相手の手番に、相手が通常の移動で払ったコスト (相手の <see cref="CardPlayer.MoveCostThisTurn"/>、足音の代償)</summary>
        OpponentMoveCost,

        /// <summary>直前の相手の手番に、相手がカードとドローで払ったコスト (相手の <see cref="CardPlayer.CardAndDrawCostThisTurn"/>、浪費の報い)</summary>
        OpponentCardAndDrawCost,
    }
}
