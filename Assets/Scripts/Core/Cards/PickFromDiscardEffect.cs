using System;
using System.Collections.Generic;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「自分の捨て札からカードを 1 枚選んで手札に加える」(拾い物、#136、docs/decisions/0036)
    /// 使ったカード自身は選べず、ほかに捨て札がなければ使えない (ユーザーの判断、#136)
    /// 選ぶのは使ったあとの段階 (<see cref="CardChoiceEffect"/>) 候補の位置は捨て札の位置 (先頭が一番前に捨てたもの) と同じ
    /// 手札に加えるのは「引く」ではないので、ドロー時は通らない
    /// </summary>
    public sealed class PickFromDiscardEffect : CardChoiceEffect
    {
        /// <summary>選ばなかったカードは捨て札に残るだけなので false</summary>
        public override bool ReordersRest => false;

        /// <summary>捨て札が 1 枚以上あれば使える 使う前 (払う前) に確かめるので、使うカード自身はまだ捨て札にない</summary>
        /// <param name="context">使う場面</param>
        /// <returns>使えるなら true</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> が null のとき</exception>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        public override bool CanApply(CardContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            return RequirePlayer(context).DiscardCount > 0;
        }

        /// <summary>捨て札のうち、使ったカード自身を除いた枚数</summary>
        /// <param name="player">使った人</param>
        /// <returns>候補の枚数</returns>
        internal override int CountCandidates(CardPlayer player)
        {
            // 使ったカードは払って捨て札の末尾に置いてから効果を与える (CardActions) ので、末尾の 1 枚が使ったカード自身
            // 選ぶ途中はほかの操作ができず捨て札は変わらないので、末尾を除いた位置はそのまま候補の位置になる
            return Math.Max(0, player.DiscardCount - 1);
        }

        /// <summary>捨て札の位置のカード</summary>
        /// <param name="player">使った人</param>
        /// <param name="index">捨て札の位置</param>
        /// <returns>そのカード</returns>
        internal override Card GetCandidate(CardPlayer player, int index)
        {
            return player.GetDiscardCard(index);
        }

        /// <summary>選んだカードを捨て札から手札に加える</summary>
        /// <param name="player">使った人</param>
        /// <param name="count">候補の枚数</param>
        /// <param name="pick">捨て札の位置</param>
        /// <param name="returnOrder">使わない</param>
        /// <returns>手札に加えたら true、手札が上限なら false</returns>
        internal override bool Take(CardPlayer player, int count, int pick, IReadOnlyList<int> returnOrder)
        {
            return player.TakeFromDiscard(pick);
        }
    }
}
