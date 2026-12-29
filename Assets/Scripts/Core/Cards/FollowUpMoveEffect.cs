using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「続けてもう一度動いてよい」(千鳥足の行軍の 2 回目、#109)
    /// 2 回目は 2 段階で選ぶ (ユーザーの判断、docs/decisions/0028) ので、この部品は動かさず、続きの移動 (<see cref="Move"/>) を場面に記録するだけにする
    /// 試合 (Match) がカードを使い終えたあとに記録を読み、2 回目の行き先を選ぶか止めるまでの途中の状態にする 2 回目の候補は 1 回目のあとの盤から出す
    /// 前の部品の結果を後で使う形は、場面の記録 (docs/decisions/0026 の 1-A) にそろえている
    /// </summary>
    public sealed class FollowUpMoveEffect : CardEffect
    {
        /// <summary>2 回目の移動の部品 行き先は 2 回目を選ぶ操作で受け取る</summary>
        public MoveEffect Move { get; }

        /// <summary>2 回目の移動の部品を決めて作る</summary>
        /// <param name="move">2 回目の移動の部品</param>
        /// <exception cref="ArgumentNullException"><paramref name="move"/> が null のとき</exception>
        public FollowUpMoveEffect(MoveEffect move)
        {
            Move = move ?? throw new ArgumentNullException(nameof(move));
        }

        /// <summary>続きの移動を場面に記録する</summary>
        /// <param name="context">使う場面</param>
        protected internal override void Apply(CardContext context)
        {
            context.RecordFollowUpMove(Move);
        }
    }
}
