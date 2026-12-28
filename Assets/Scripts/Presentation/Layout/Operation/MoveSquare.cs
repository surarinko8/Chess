using Chess.Core.Board;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 移動モードで光らせるマス 1 つ分の表示用の情報 行き先のマスと、そこへ動くコストと、今のコストで払えるか (Issue #91)
    /// 払えないマスも一覧に含め、画面が「払えるマス」と「コストが足りないマス」を見分けて見せられるようにする
    /// </summary>
    public readonly struct MoveSquare
    {
        /// <summary>行き先のマス</summary>
        public BoardPosition Position { get; }

        /// <summary>そのマスへ動くときに払うコスト</summary>
        public int Cost { get; }

        /// <summary>今の残りのコストで払えるか</summary>
        public bool IsAffordable { get; }

        /// <summary>マスとコストと、払えるかを指定して作る</summary>
        /// <param name="position">行き先のマス</param>
        /// <param name="cost">そのマスへ動くときに払うコスト</param>
        /// <param name="isAffordable">今の残りのコストで払えるか</param>
        public MoveSquare(BoardPosition position, int cost, bool isAffordable)
        {
            Position = position;
            Cost = cost;
            IsAffordable = isAffordable;
        }
    }
}
