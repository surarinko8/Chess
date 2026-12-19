using System;

namespace Chess.Core.Turns
{
    /// <summary>
    /// ターンのコストの残り。ドロー・カードの使用・移動で共用する (docs/design/game-design.md「ターンとコスト」)。
    /// ターン開始で決め方 (ICostSupply) の量が補充され、支払いで減る。
    /// </summary>
    public sealed class TurnCost
    {
        /// <summary>1ターンの量の決め方。</summary>
        private readonly ICostSupply _supply;

        /// <summary>今のコストの残り。</summary>
        public int Remaining { get; private set; }

        /// <summary>量の決め方を指定して作る。ターンを始めるまで残りは 0。</summary>
        /// <param name="supply">1ターンの量の決め方。</param>
        /// <exception cref="ArgumentNullException"><paramref name="supply"/> が null のとき。</exception>
        public TurnCost(ICostSupply supply)
        {
            _supply = supply ?? throw new ArgumentNullException(nameof(supply));
        }

        /// <summary>
        /// ターンを始め、そのターンの量に残りを置き換える。
        /// #6 までの仮: 残りの持ち越しは未決定のため、前のターンの残りは捨てる。#6 の決定後に見直す (docs/decisions/0008)。
        /// </summary>
        /// <param name="turn">ターン番号 (1 から始まる)。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="turn"/> が 1 未満のとき。</exception>
        /// <exception cref="InvalidOperationException">決め方が負の量を返したとき。</exception>
        public void StartTurn(int turn)
        {
            if (turn < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(turn), turn, "ターン番号は 1 以上。");
            }
            var amount = _supply.AmountForTurn(turn);
            if (amount < 0)
            {
                throw new InvalidOperationException("コストの量の決め方が負の値を返した。");
            }
            Remaining = amount;
        }

        /// <summary>残りで払えるかを調べる。残りは変えない。</summary>
        /// <param name="amount">払う量。</param>
        /// <returns>払えれば true。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が負のとき。</exception>
        public bool CanPay(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "支払う量は 0 以上。");
            }
            return amount <= Remaining;
        }

        /// <summary>払えるなら払って残りを減らす。足りなければ何も変えない。</summary>
        /// <param name="amount">払う量。</param>
        /// <returns>払えたら true。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が負のとき。</exception>
        public bool TryPay(int amount)
        {
            if (!CanPay(amount))
            {
                return false;
            }
            Remaining -= amount;
            return true;
        }
    }
}
