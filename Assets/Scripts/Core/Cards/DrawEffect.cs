using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「カードを決まった枚数引く (手札の上限まで)」(docs/design/game-design.md「デッキと手札」、docs/decisions/0024)
    /// 効果で引くときは、ドローのコストを払わず、その手番のドローの回数にも数えない (#107 で決定) 山札が空なら捨て札を切り直す
    /// </summary>
    public sealed class DrawEffect : CardEffect
    {
        /// <summary>引く枚数 1 以上</summary>
        public int Count { get; }

        /// <summary>引く枚数を決めて作る</summary>
        /// <param name="count">引く枚数 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> が 1 未満のとき</exception>
        public DrawEffect(int count)
        {
            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "引く枚数は 1 以上");
            }
            Count = count;
        }

        /// <summary>使ったプレイヤーが引く 手札の上限か、引けるカードがなくなったら止める</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            RequirePlayer(context).DrawByEffect(Count);
        }
    }
}
