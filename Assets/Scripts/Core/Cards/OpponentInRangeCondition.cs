using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 条件「相手の駒が、自分の駒から見た決まった範囲のマスにいる」(騎士の挑戦状の「相手の駒が L 字の位置にいれば」、#110、docs/decisions/0026)
    /// 範囲は攻撃カードと同じ形 (<see cref="AttackRange"/>) で表し、使った駒を中心に求める 状態は変えない
    /// </summary>
    public sealed class OpponentInRangeCondition : CardCondition
    {
        /// <summary>相手の駒がいるかを調べる範囲</summary>
        public AttackRange Range { get; }

        /// <summary>範囲を決めて作る</summary>
        /// <param name="range">相手の駒がいるかを調べる範囲</param>
        /// <exception cref="ArgumentNullException"><paramref name="range"/> が null のとき</exception>
        public OpponentInRangeCondition(AttackRange range)
        {
            Range = range ?? throw new ArgumentNullException(nameof(range));
        }

        /// <summary>相手の駒が範囲のマスにいるかを返す</summary>
        /// <param name="context">使う場面</param>
        /// <returns>いれば true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">駒と盤だけで作った場面 (試合の外) のとき</exception>
        public override bool IsMet(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            var opponent = context.Opponent ?? throw new InvalidOperationException("この条件は試合の中の場面 (相手を持つ CardContext) でだけ確かめられる");
            if (!context.Board.TryGetPosition(opponent.Piece, out var target))
            {
                return false;
            }
            // 作業用のバッファは場面に 1 つ持つものを使い回し、使い終えたら空にして返す
            var positions = context.ScratchPositions;
            Range.GetPositions(context, positions);
            var found = positions.Contains(target);
            positions.Clear();
            return found;
        }
    }
}
