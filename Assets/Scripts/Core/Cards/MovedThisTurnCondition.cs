using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 条件「この手番に自分の駒が移動した」(風車への突撃、#108、docs/decisions/0026)
    /// 使った人の欄 (<see cref="CardPlayer.MovesThisTurn"/>) を読む 通常の移動もカードによる移動も数える (ユーザーの判断、#108)
    /// 欄は試合のプレイヤーにしかないので、試合の中の場面でだけ確かめられる
    /// </summary>
    public sealed class MovedThisTurnCondition : CardCondition
    {
        /// <summary>使った人の駒がこの手番に 1 回以上移動したかを返す</summary>
        /// <param name="context">使う場面</param>
        /// <returns>移動していれば true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">駒と盤だけで作った場面 (試合の外) のとき</exception>
        public override bool IsMet(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            var player = context.Player ?? throw new InvalidOperationException("この条件は試合の中の場面 (プレイヤーを持つ CardContext) でだけ確かめられる");
            return player.MovesThisTurn > 0;
        }
    }
}
