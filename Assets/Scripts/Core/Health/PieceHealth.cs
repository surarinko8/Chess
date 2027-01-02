using System;
using Chess.Core.Config;

namespace Chess.Core.Health
{
    /// <summary>
    /// 駒 1 つぶんの体力。ダメージと回復を受け、0 になると戦闘不能になる。
    /// 最大体力と回復の上限は GameConfig から取る (Q-02、docs/decisions/0006)。勝敗の判定はここでは行わない。
    /// 戦闘不能 (体力 0) の駒は復活せず、回復もダメージも効かない。複数の駒へ効果を一括で与える呼び出し側が
    /// 戦闘不能の駒を除く手間を持たずに済むよう、例外にせず何もしない。
    /// </summary>
    public sealed class PieceHealth
    {
        /// <summary>現在の体力。0 以上。</summary>
        public int Current { get; private set; }

        /// <summary>最大体力。</summary>
        public int Max { get; }

        /// <summary>
        /// 試合中に一番低くなったときの体力。始めは最大体力で、ダメージで下がり、回復しても戻らない。
        /// 15 ターンで決着しないときに、相手をどこまで削ったかを比べるために使う (docs/design/game-design.md「勝敗」、#23)。
        /// </summary>
        public int Lowest { get; private set; }

        /// <summary>回復で最大体力を超えてよいか。</summary>
        private readonly bool _allowOverheal;

        /// <summary>体力が 0 で戦闘不能か。</summary>
        public bool IsDefeated => Current == 0;

        /// <summary>最大体力で始まる体力を作る。</summary>
        /// <param name="config">最大体力を持つ設定。</param>
        public PieceHealth(GameConfig config)
        {
            Max = config.MaxHealth;
            Current = Max;
            Lowest = Max;
            _allowOverheal = config.AllowOverheal;
        }

        /// <summary>ダメージを受ける。体力は 0 より小さくならない。</summary>
        /// <param name="amount">ダメージ量。1 以上。</param>
        /// <exception cref="ArgumentOutOfRangeException">amount が 0 以下のとき。</exception>
        public void Damage(int amount)
        {
            RequirePositive(amount, nameof(amount));
            // 戦闘不能の駒は何もしない (体力は 0 のまま)。
            Current = Math.Max(0, Current - amount);
            Lowest = Math.Min(Lowest, Current);
        }

        /// <summary>回復する。戦闘不能なら何もしない。上限は GameConfig.AllowOverheal に従う。最低値 (<see cref="Lowest"/>) は変えない。</summary>
        /// <param name="amount">回復量。1 以上。</param>
        /// <exception cref="ArgumentOutOfRangeException">amount が 0 以下のとき。</exception>
        public void Heal(int amount)
        {
            RequirePositive(amount, nameof(amount));
            Current = HealedValue(amount);
        }

        /// <summary>
        /// 体力を指定の値に書き換える ダメージや回復ではないので、タイミングも戦闘不能かどうかも見ずに書き換える
        /// 最低値 (<see cref="Lowest"/>) はダメージと同じく、下がったときだけ下げる (上げても戻らない)
        /// デバッグ用の口 (<see cref="Matches.MatchDebug"/>、#146、docs/decisions/0039) だけが使い、通常の試合の流れからは呼ばない
        /// </summary>
        /// <param name="value">新しい体力 0 以上、最大体力以下</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> が 0 より小さいか最大体力より大きいとき</exception>
        internal void SetCurrent(int value)
        {
            if (value < 0 || value > Max)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "体力は 0 以上、最大体力以下");
            }
            Current = value;
            Lowest = Math.Min(Lowest, Current);
        }

        /// <summary>
        /// 回復した場合に実際に増える量を返す。体力は変えない。
        /// 回復カードを使う前に「満タンで効果がない」ことを画面 (#26) が知るために使う。
        /// </summary>
        /// <param name="amount">回復量。1 以上。</param>
        /// <returns>上限で切った後の増える量。戦闘不能か、超過不可で満タンなら 0。</returns>
        /// <exception cref="ArgumentOutOfRangeException">amount が 0 以下のとき。</exception>
        public int PreviewHeal(int amount)
        {
            RequirePositive(amount, nameof(amount));
            return HealedValue(amount) - Current;
        }

        /// <summary>回復した後の体力を計算する。体力は変えない。<see cref="Heal"/> と <see cref="PreviewHeal"/> で同じ計算を使うために分けている。</summary>
        /// <param name="amount">回復量。1 以上。</param>
        /// <returns>回復した後の体力。</returns>
        private int HealedValue(int amount)
        {
            // 戦闘不能の駒は復活しない。
            if (IsDefeated)
            {
                return Current;
            }
            var healed = Current + amount;
            // 超過不可のときだけ上限で切る。既に上限超過の体力は減らさない。
            return _allowOverheal ? healed : Math.Max(Current, Math.Min(Max, healed));
        }

        /// <summary>値が 1 以上であることを確かめる。</summary>
        /// <param name="value">確かめる値。</param>
        /// <param name="name">例外に載せる項目名。</param>
        private static void RequirePositive(int value, string name)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(name, value, name + " は 1 以上でなければならない。");
            }
        }
    }
}
