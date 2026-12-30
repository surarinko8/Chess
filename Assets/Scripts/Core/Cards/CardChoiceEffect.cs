using System;
using System.Collections.Generic;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「カードを選んで手札に加える」の基底 (古い地図・拾い物、#136、docs/decisions/0036)
    /// 使ってから選ぶ段階に入る (ユーザーの判断、#136) ので、この部品は使ったときには選ばず、選ぶ候補の枚数を数えて場面に記録するだけにする
    /// 試合 (Match) がカードを使い終えたあとに記録を読んで「選ぶ途中」にし、選ぶ操作でこの部品の <see cref="Take"/> を呼ぶ (千鳥足の行軍の 2 回目と同じ形、docs/decisions/0028)
    /// 部品は作った後に変わらず複数のカードで共有するので、使うたびの値 (候補の枚数) は試合が持つ
    /// </summary>
    public abstract class CardChoiceEffect : CardEffect
    {
        /// <summary>
        /// 手札に加えなかった候補を、選んだ順に戻すか (古い地図は true、拾い物は false)
        /// 画面は true のとき、残りの並びも選ばせる
        /// </summary>
        public abstract bool ReordersRest { get; }

        /// <summary>選ぶ候補の枚数を数える 0 なら選ぶ段階に入らない</summary>
        /// <param name="player">使った人 カードは払って捨て札の末尾に置いたあと</param>
        /// <returns>候補の枚数 0 以上</returns>
        internal abstract int CountCandidates(CardPlayer player);

        /// <summary>候補のカードを見る</summary>
        /// <param name="player">使った人</param>
        /// <param name="index">候補の位置 0 から候補の枚数 - 1</param>
        /// <returns>そのカード</returns>
        internal abstract Card GetCandidate(CardPlayer player, int index);

        /// <summary>
        /// 選んだ候補を手札に加え、<see cref="ReordersRest"/> なら残りを指定の順で戻す 選び方は <see cref="IsValidChoice"/> で確かめてから呼ぶ
        /// 手札が上限なら何も変えずに false を返す (使ったカードを先に捨て札に置くので、選ぶ途中の手札は上限より少なく、実際には起きない)
        /// </summary>
        /// <param name="player">使った人</param>
        /// <param name="count">候補の枚数</param>
        /// <param name="pick">手札に加える候補の位置</param>
        /// <param name="returnOrder">戻す残りの候補の位置を、戻したあとの並びの上から順に並べたもの 戻さない部品では使わない</param>
        /// <returns>手札に加えたら true、手札が上限なら false</returns>
        internal abstract bool Take(CardPlayer player, int count, int pick, IReadOnlyList<int> returnOrder);

        /// <summary>
        /// 選び方が正しいかを返す 状態は変えない
        /// pick は 0 から count - 1 で、<see cref="ReordersRest"/> なら returnOrder が pick を除いた位置をちょうど 1 回ずつ含み (候補が 1 枚なら null か空)、
        /// そうでなければ returnOrder は null か空
        /// </summary>
        /// <param name="count">候補の枚数</param>
        /// <param name="pick">手札に加える候補の位置</param>
        /// <param name="returnOrder">戻す残りの候補の並び</param>
        /// <returns>正しければ true</returns>
        public bool IsValidChoice(int count, int pick, IReadOnlyList<int> returnOrder)
        {
            if (ReordersRest)
            {
                return PlayerCards<Card>.IsValidDeckTopChoice(count, pick, returnOrder);
            }
            return pick >= 0 && pick < count && (returnOrder == null || returnOrder.Count == 0);
        }

        /// <summary>候補を数え、1 枚以上あれば選ぶ途中にするよう場面に記録する 0 枚なら何もしない (効果はないが使える、ユーザーの判断、#136)</summary>
        /// <param name="context">使う場面</param>
        /// <exception cref="InvalidOperationException">試合の外の場面のとき</exception>
        protected internal override void Apply(CardContext context)
        {
            var count = CountCandidates(RequirePlayer(context));
            if (count > 0)
            {
                context.RecordCardChoice(this, count);
            }
        }
    }
}
