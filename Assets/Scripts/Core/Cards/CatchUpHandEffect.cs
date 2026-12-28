using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「手札が相手より少なければ、同じ枚数になるまで引く (最大枚数と手札の上限まで)」(仕様書「カード一覧」の common-balance-scale、docs/decisions/0024)
    /// 比べるのは、使ったカードを捨て札に置いた後の手札 (docs/decisions/0018 の順番) 相手以上なら何もしないが、カードは使える
    /// 効果で引くときは、ドローのコストを払わず、その手番のドローの回数にも数えない (#107 で決定) 山札が空なら捨て札を切り直す
    /// </summary>
    public sealed class CatchUpHandEffect : CardEffect
    {
        /// <summary>1 回に引く最大枚数 1 以上</summary>
        public int MaxCount { get; }

        /// <summary>最大枚数を決めて作る</summary>
        /// <param name="maxCount">1 回に引く最大枚数 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxCount"/> が 1 未満のとき</exception>
        public CatchUpHandEffect(int maxCount)
        {
            if (maxCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCount), maxCount, "最大枚数は 1 以上");
            }
            MaxCount = maxCount;
        }

        /// <summary>使ったプレイヤーが、相手との差・最大枚数・手札の上限のうち一番少ない枚数だけ引く</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            var player = RequirePlayer(context);
            var shortage = context.Opponent.HandCount - player.HandCount;
            var room = player.HandLimit - player.HandCount;
            var count = Math.Min(shortage, Math.Min(MaxCount, room));
            if (count <= 0)
            {
                return;
            }
            player.DrawByEffect(count);
        }
    }
}
