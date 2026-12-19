using System;

namespace Chess.Core.Config
{
    /// <summary>
    /// ゲームの設定値。盤の広さ・駒の体力・引き分けのターン数は未決定 (Q-01, Q-02, Q-04) のため、
    /// 既定値を持たず、作るときに必ず指定する。
    /// </summary>
    public sealed class GameConfig
    {
        /// <summary>盤の幅 (マス数)。</summary>
        public int BoardWidth { get; }

        /// <summary>盤の高さ (マス数)。</summary>
        public int BoardHeight { get; }

        /// <summary>駒の最大体力。</summary>
        public int MaxHealth { get; }

        /// <summary>引き分けになるターン数。</summary>
        public int DrawTurnLimit { get; }

        /// <summary>
        /// 回復で最大体力を超えてよいか。未決定 (#5) のため既定値を持たず指定させる。
        /// 決定までは false (超えない) で使う (docs/decisions/0006)。
        /// </summary>
        public bool AllowOverheal { get; }

        /// <summary>設定を作る。数値はすべて 1 以上でなければならない。</summary>
        /// <param name="boardWidth">盤の幅。</param>
        /// <param name="boardHeight">盤の高さ。</param>
        /// <param name="maxHealth">駒の最大体力。</param>
        /// <param name="drawTurnLimit">引き分けのターン数。</param>
        /// <param name="allowOverheal">回復で最大体力を超えてよいか。</param>
        /// <exception cref="ArgumentOutOfRangeException">0 以下の値が渡されたとき。</exception>
        public GameConfig(int boardWidth, int boardHeight, int maxHealth, int drawTurnLimit, bool allowOverheal)
        {
            BoardWidth = Require(boardWidth, nameof(boardWidth));
            BoardHeight = Require(boardHeight, nameof(boardHeight));
            MaxHealth = Require(maxHealth, nameof(maxHealth));
            DrawTurnLimit = Require(drawTurnLimit, nameof(drawTurnLimit));
            AllowOverheal = allowOverheal;
        }

        /// <summary>値が 1 以上であることを確かめて返す。</summary>
        /// <param name="value">確かめる値。</param>
        /// <param name="name">例外に載せる項目名。</param>
        private static int Require(int value, string name)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(name, value, name + " は 1 以上でなければならない。");
            }
            return value;
        }
    }
}
