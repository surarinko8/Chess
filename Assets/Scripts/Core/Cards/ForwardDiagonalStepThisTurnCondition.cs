using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 条件「この手番に自分の駒が斜め前に 1 マス動いた」(槍の隊列、#136、docs/decisions/0026 の条件の形)
    /// 使った人の欄 (<see cref="CardPlayer.ForwardDiagonalStepsThisTurn"/>) を読む 数えるのはポーンの駒だけで、持ち主に数える (#120 の欄と同じ数え方、ユーザーの判断)
    /// 欄は試合のプレイヤーにしかないので、試合の中の場面でだけ確かめられる
    /// </summary>
    public sealed class ForwardDiagonalStepThisTurnCondition : CardCondition
    {
        /// <summary>使った人の駒がこの手番に斜め前に 1 マス以上動いたかを返す</summary>
        /// <param name="context">使う場面</param>
        /// <returns>動いていれば true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">駒と盤だけで作った場面 (試合の外) のとき</exception>
        public override bool IsMet(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            var player = context.Player ?? throw new InvalidOperationException("この条件は試合の中の場面 (プレイヤーを持つ CardContext) でだけ確かめられる");
            return player.ForwardDiagonalStepsThisTurn > 0;
        }
    }
}
