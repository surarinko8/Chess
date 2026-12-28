using System;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「手札が上限になるまで引く」(仕様書「カード一覧」の king-pavilion、docs/decisions/0024)
    /// 上限は設定の手札の上限 (GameConfig.HandLimit) で、既に上限なら引かない
    /// 効果で引くときは、ドローのコストを払わず、その手番のドローの回数にも数えない (#107 で決定) 山札が空なら捨て札を切り直す
    /// </summary>
    public sealed class FillHandEffect : CardEffect
    {
        /// <summary>使ったプレイヤーが、手札が上限になるまで引く 引けるカードがなくなったら止める</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            var player = RequirePlayer(context);
            // 上限を超えて持っていることはないが、負の枚数を渡さないよう 0 で止める
            player.DrawByEffect(Math.Max(0, player.HandLimit - player.HandCount));
        }
    }
}
