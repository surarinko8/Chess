using System;

namespace Chess.Core.Config
{
    /// <summary>
    /// ゲームの設定値。標準の値は <see cref="Standard"/> にまとめ、
    /// テストなどで別の値を使うときは作るときに指定する。1 ターンのコスト量は未決定 (Q-03) のためここには含めない。
    /// </summary>
    public sealed class GameConfig
    {
        /// <summary>デッキの標準枚数。#10 で決定済み。</summary>
        private const int DefaultDeckSize = 30;

        /// <summary>同じカードの標準の上限枚数。#10 で決定済み。</summary>
        private const int DefaultMaxCopiesPerCard = 3;

        /// <summary>最初の手札の標準枚数。#10 で決定済み。</summary>
        private const int DefaultInitialHandSize = 3;

        /// <summary>手札の標準の上限枚数。#10 で決定済み (上限のときのドローは Q-09)。</summary>
        private const int DefaultHandLimit = 5;

        /// <summary>手番の 1 枚目のドローの標準コスト。#10 で決定済み。</summary>
        private const int DefaultFirstDrawCost = 1;

        /// <summary>手番の 2 枚目以降のドローの標準コスト。#10 で決定済み。</summary>
        private const int DefaultExtraDrawCost = 2;

        /// <summary>
        /// 標準の設定。盤 8×8 (Q-01)、最大体力 20 で回復は最大体力を超えない (Q-02)、
        /// 15 ターンで引き分けの判定 (Q-04)。値は仕様の決定ログによる。
        /// </summary>
        public static GameConfig Standard { get; } = new GameConfig(
            boardWidth: 8, boardHeight: 8, maxHealth: 20, drawTurnLimit: 15, allowOverheal: false,
            deckSize: DefaultDeckSize, maxCopiesPerCard: DefaultMaxCopiesPerCard, initialHandSize: DefaultInitialHandSize,
            handLimit: DefaultHandLimit, firstDrawCost: DefaultFirstDrawCost, extraDrawCost: DefaultExtraDrawCost);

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

        /// <summary>デッキの枚数 (#10 で 30 枚に決定)。</summary>
        public int DeckSize { get; }

        /// <summary>同じカードをデッキに入れてよい枚数 (#10 で 3 枚に決定)。</summary>
        public int MaxCopiesPerCard { get; }

        /// <summary>最初の手札の枚数 (#10 で 3 枚に決定)。</summary>
        public int InitialHandSize { get; }

        /// <summary>手札の上限枚数 (#10 で 5 枚に決定)。</summary>
        public int HandLimit { get; }

        /// <summary>1回の手番の 1 枚目のドローに払うコスト (#10 で 1)。</summary>
        public int FirstDrawCost { get; }

        /// <summary>1回の手番の 2 枚目以降のドローに 1 枚ごとに払うコスト (#10 で 2)。</summary>
        public int ExtraDrawCost { get; }

        /// <summary>
        /// 盤と体力の設定だけを指定して作る。デッキと手札の値は <see cref="Standard"/> と同じ決定済みの値になる
        /// (既存のテストが盤の値だけを変えて使うため)。
        /// </summary>
        /// <param name="boardWidth">盤の幅。</param>
        /// <param name="boardHeight">盤の高さ。</param>
        /// <param name="maxHealth">駒の最大体力。</param>
        /// <param name="drawTurnLimit">引き分けのターン数。</param>
        /// <param name="allowOverheal">回復で最大体力を超えてよいか。</param>
        /// <exception cref="ArgumentOutOfRangeException">0 以下の値が渡されたとき。</exception>
        public GameConfig(int boardWidth, int boardHeight, int maxHealth, int drawTurnLimit, bool allowOverheal)
            : this(boardWidth, boardHeight, maxHealth, drawTurnLimit, allowOverheal,
                DefaultDeckSize, DefaultMaxCopiesPerCard, DefaultInitialHandSize, DefaultHandLimit, DefaultFirstDrawCost, DefaultExtraDrawCost)
        {
        }

        /// <summary>設定を作る。数値はすべて 1 以上でなければならない。</summary>
        /// <param name="boardWidth">盤の幅。</param>
        /// <param name="boardHeight">盤の高さ。</param>
        /// <param name="maxHealth">駒の最大体力。</param>
        /// <param name="drawTurnLimit">引き分けのターン数。</param>
        /// <param name="allowOverheal">回復で最大体力を超えてよいか。</param>
        /// <param name="deckSize">デッキの枚数。</param>
        /// <param name="maxCopiesPerCard">同じカードを入れてよい枚数。</param>
        /// <param name="initialHandSize">最初の手札の枚数。</param>
        /// <param name="handLimit">手札の上限枚数。</param>
        /// <param name="firstDrawCost">手番の 1 枚目のドローのコスト。</param>
        /// <param name="extraDrawCost">手番の 2 枚目以降のドローのコスト。</param>
        /// <exception cref="ArgumentOutOfRangeException">0 以下の値が渡されたとき。</exception>
        public GameConfig(int boardWidth, int boardHeight, int maxHealth, int drawTurnLimit, bool allowOverheal,
            int deckSize, int maxCopiesPerCard, int initialHandSize, int handLimit, int firstDrawCost, int extraDrawCost)
        {
            DeckSize = Require(deckSize, nameof(deckSize));
            MaxCopiesPerCard = Require(maxCopiesPerCard, nameof(maxCopiesPerCard));
            InitialHandSize = Require(initialHandSize, nameof(initialHandSize));
            HandLimit = Require(handLimit, nameof(handLimit));
            FirstDrawCost = Require(firstDrawCost, nameof(firstDrawCost));
            ExtraDrawCost = Require(extraDrawCost, nameof(extraDrawCost));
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
