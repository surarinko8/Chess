using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 使ったプレイヤーの手札の枚数だけ回復する量 (野営の鍋の「自分の手札の枚数と同じだけ回復する (このカードは数えない)」、#137)
    /// 使う前の問い合わせではカードが手札にあるので 1 枚引き、払ったあとの効果ではもう手札にないので引かない どちらも同じ量になる
    /// </summary>
    public sealed class HandCountHeal : HealAmount
    {
        /// <summary>使ったカード以外の手札の枚数を返す</summary>
        /// <param name="context">使う場面</param>
        /// <param name="cardInHand">使うカードがまだ手札にあるか</param>
        /// <returns>回復量 0 以上</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">駒と盤だけの場面 (手札を持たない) のとき</exception>
        public override int GetAmount(CardContext context, bool cardInHand)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            var player = context.Player ?? throw new InvalidOperationException("この決め方は試合の中の場面 (プレイヤーを持つ CardContext) でだけ使える");
            return Math.Max(0, player.HandCount - (cardInHand ? 1 : 0));
        }
    }
}
