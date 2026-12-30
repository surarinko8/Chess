using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 条件「相手の手札が決まった枚数以下」(霧の刃の「相手の手札が 3 枚以下なら +2」、#120、docs/decisions/0026)
    /// 使った人の相手の手札の枚数 (<see cref="CardPlayer.HandCount"/>) を読む 相手の状態は試合の中の場面にしかないので、試合の中でだけ確かめられる
    /// </summary>
    public sealed class OpponentHandAtMostCondition : CardCondition
    {
        /// <summary>この枚数以下なら満たす 0 以上</summary>
        public int Count { get; }

        /// <summary>枚数を決めて作る</summary>
        /// <param name="count">この枚数以下なら満たす 0 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> が負のとき</exception>
        public OpponentHandAtMostCondition(int count)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "枚数は 0 以上");
            }
            Count = count;
        }

        /// <summary>相手の手札が <see cref="Count"/> 枚以下かを返す</summary>
        /// <param name="context">使う場面</param>
        /// <returns>以下なら true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">駒と盤だけで作った場面 (試合の外) のとき</exception>
        public override bool IsMet(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            var opponent = context.Opponent ?? throw new InvalidOperationException("この条件は試合の中の場面 (相手の状態を持つ CardContext) でだけ確かめられる");
            return opponent.HandCount <= Count;
        }
    }
}
