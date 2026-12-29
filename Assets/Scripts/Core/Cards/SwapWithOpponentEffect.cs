using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「自分の駒と相手の駒の位置を入れ替える」(入れ替えの仮面、#109)
    /// 対象は選ばせず、行き先を付けずに使う 入れ替えは移動として扱わない (ユーザーの判断、docs/decisions/0028)
    /// そのため移動のタイミング (移動開始時・移動中・移動終了時) は呼ばず、この手番の移動の回数にも数えない
    /// 相手の駒を使うので、試合の中の場面 (相手の状態を持つ場面) でだけ使える
    /// </summary>
    public sealed class SwapWithOpponentEffect : CardEffect
    {
        /// <summary>自分の駒と相手の駒がどちらも盤上にあれば true</summary>
        /// <param name="context">使う場面</param>
        /// <returns>入れ替えられるなら true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">駒と盤だけで作った場面 (試合の外) のとき</exception>
        public override bool CanApply(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            var opponent = RequireOpponent(context);
            // 試合では両者の駒は盤上にあり取り除かれないが、盤の入れ替えは盤上にない駒で例外になるので、使う前に確かめておく
            return context.Board.TryGetPosition(context.User, out _) && context.Board.TryGetPosition(opponent.Piece, out _);
        }

        /// <summary>自分の駒と相手の駒の位置を入れ替える</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            context.Board.Swap(context.User, RequireOpponent(context).Piece);
        }

        /// <summary>場面から相手のプレイヤーを取り出す</summary>
        /// <param name="context">使う場面</param>
        /// <returns>相手のプレイヤー</returns>
        /// <exception cref="InvalidOperationException">駒と盤だけで作った場面 (試合の外) のとき</exception>
        private static CardPlayer RequireOpponent(CardContext context)
        {
            return context.Opponent ?? throw new InvalidOperationException("この部品は試合の中の場面 (相手を持つ CardContext) でだけ使える");
        }
    }
}
