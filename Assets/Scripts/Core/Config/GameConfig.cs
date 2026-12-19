using System;

namespace Chess.Core.Config
{
    /// <summary>
    /// ゲームの設定値。標準の値は <see cref="Standard"/> にまとめ、
    /// テストなどで別の値を使うときは作るときに指定する。1 ターンのコスト量は未決定 (Q-03) のためここには含めない。
    /// </summary>
    public sealed class GameConfig
    {
        /// <summary>
        /// 標準の設定。盤 8×8 (Q-01)、最大体力 20 で回復は最大体力を超えない (Q-02)、
        /// 15 ターンで引き分けの判定 (Q-04)。値は仕様の決定ログによる。
        /// </summary>
        public static GameConfig Standard { get; } = new GameConfig(
            boardWidth: 8, boardHeight: 8, maxHealth: 20, drawTurnLimit: 15, allowOverheal: false);

        /// <summary>盤の幅 (マス数)。</summary>
        public int BoardWidth { get; }

        /// <summary>盤の高さ (マス数)。</summary>
        public int BoardHeight { get; }

        /// <summary>駒の最大体力。</summary>
        public int MaxHealth { get; }

        /// <summary>引き分けになるターン数。</summary>
        public int DrawTurnLimit { get; }

        /// <summary>
        /// 回復で最大体力を超えてよいか。Q-02 で「超えない」(false) に決定済み。
        /// 別の値はテストなどのために指定できる (docs/decisions/0006)。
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
