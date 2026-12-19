using System;

namespace Chess.Core.Turns
{
    /// <summary>どのターンでも同じ量を返す決め方。テストと、量が決まるまでの仮の用途で使う (Q-03)。</summary>
    public sealed class FixedCostSupply : ICostSupply
    {
        /// <summary>毎ターンの量。</summary>
        private readonly int _amount;

        /// <summary>毎ターンの量を指定して作る。</summary>
        /// <param name="amount">毎ターン補充する量。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> が負のとき。</exception>
        public FixedCostSupply(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "コストの量は 0 以上。");
            }
            _amount = amount;
        }

        /// <summary>ターンに関係なく、作るときに指定した量を返す。</summary>
        /// <param name="turn">ターン番号。使わない。</param>
        /// <returns>毎ターンの量。</returns>
        public int AmountForTurn(int turn)
        {
            return _amount;
        }
    }
}
