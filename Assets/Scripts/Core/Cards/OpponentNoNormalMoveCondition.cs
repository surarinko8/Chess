using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 条件「相手の駒が直前の手番に通常の移動をしていない」(鎖の一閃の +3、#120、docs/decisions/0032)
    /// 相手の欄 (<see cref="CardPlayer.NormalMovesThisTurn"/>) は相手の次の手番の始めまで残るので、自分の手番に読むと直前の相手の手番の回数になる
    /// カードによる移動だけなら満たす 試合の最初の手番 (直前の相手の手番がない) も「何もしなかった」とみなして満たす (ユーザーの判断、#120)
    /// </summary>
    public sealed class OpponentNoNormalMoveCondition : CardCondition
    {
        /// <summary>相手の通常の移動の回数が 0 かを返す</summary>
        /// <param name="context">使う場面</param>
        /// <returns>通常の移動をしていなければ true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">駒と盤だけで作った場面 (試合の外) のとき</exception>
        public override bool IsMet(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            var opponent = context.Opponent ?? throw new InvalidOperationException("この条件は試合の中の場面 (相手の状態を持つ CardContext) でだけ確かめられる");
            return opponent.NormalMovesThisTurn == 0;
        }
    }
}
