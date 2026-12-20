using Chess.Core.Board;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 「盤のマスが選ばれた」という出来事を受け取る側。入力の方法 (マウス・タッチ、CPU、オンライン、開発用の交互操作) と、
    /// 選ばれた後の操作 (移動モード、将来のカードの範囲指定) を切り離すための取り決め (docs/decisions/0011)。
    /// <para>
    /// 入力側は、どう選ばれたかを知らせるだけで、移動モードなどの中身を知らない。操作の側は、どこから来た選択かを知らない。
    /// そのため、入力を足したり (CPU・オンライン)、操作を足したり (#26 のカード) しても、もう片方は変わらない。
    /// </para>
    /// </summary>
    public interface ISquareSelectionHandler
    {
        /// <summary>盤のマスが選ばれたときに呼ぶ。座標が盤の中にあるかの確認は、入力側が済ませてから渡す。</summary>
        /// <param name="position">選ばれたマス。</param>
        void OnSquareSelected(BoardPosition position);

        /// <summary>
        /// どのマスも選ばずに、盤の外 (盤の周り) が選ばれたときに呼ぶ。
        /// 操作の側は、選択の取り消しなどに使う。
        /// </summary>
        void OnSelectionCleared();
    }
}
