using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 部品「直前の相手の手番に、相手の駒が自分の駒の左右の隣のマスへ移動してきたときだけ使える」(仕様書「カード一覧」の通りがけの一突き、#135)
    /// 効果は持たず、使える条件だけを足す (1 回の手番に 1 枚だけの <see cref="OncePerTurnEffect"/> と同じ形)
    /// 判定は、相手がその手番に最後に終えた移動が自分の駒の左右の隣で終わったか (相手の <see cref="CardPlayer.LastMoveEndedBesideOpponent"/>、ユーザーの判断、docs/decisions/0037)
    /// 使う時点で相手の駒が左右の隣にいることは、行き先の形 (<see cref="EnPassantMoveShape"/>) が見る 隣にいなければ候補がない
    /// </summary>
    public sealed class OpponentMovedBesideEffect : CardEffect
    {
        /// <summary>相手の最後の移動が自分の駒の左右の隣で終わっていれば true</summary>
        /// <param name="context">使う場面</param>
        /// <returns>使えるなら true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        public override bool CanApply(CardContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            RequirePlayer(context);
            // 相手の欄は自分のターン開始時に戻らず、相手の手番の値のまま残っている (docs/decisions/0032 の形) 自分の手番に読むと直前の相手の手番の値になる
            return context.Opponent.LastMoveEndedBesideOpponent;
        }

        /// <summary>何もしない (条件だけの部品)</summary>
        /// <param name="context">使う場面</param>
        protected internal override void Apply(CardContext context)
        {
        }
    }
}
