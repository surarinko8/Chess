using System;
using System.Collections.Generic;

namespace Chess.Core.Cards
{
    /// <summary>
    /// 効果の部品「デッキの上から決まった枚数を見て 1 枚を手札に加え、残りを好きな順でデッキの上に戻す」(古い地図、#136、docs/decisions/0036)
    /// デッキが決まった枚数より少なければ、あるだけ見る (捨て札は切り直さない) 0 枚なら効果はないが使える (ユーザーの判断、#136)
    /// 選ぶのは使ったあとの段階 (<see cref="CardChoiceEffect"/>) 候補の位置 0 がデッキの一番上
    /// 手札に加えるのは「引く」ではないので、ドロー時は通らない
    /// </summary>
    public sealed class LookAtDeckTopEffect : CardChoiceEffect
    {
        /// <summary>見る枚数 1 以上</summary>
        public int Count { get; }

        /// <summary>見る枚数を決めて作る</summary>
        /// <param name="count">見る枚数 1 以上</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> が 1 未満のとき</exception>
        public LookAtDeckTopEffect(int count)
        {
            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "見る枚数は 1 以上");
            }
            Count = count;
        }

        /// <summary>残りを好きな順でデッキの上に戻すので true</summary>
        public override bool ReordersRest => true;

        /// <summary>見る枚数とデッキの枚数の少ないほう</summary>
        /// <param name="player">使った人</param>
        /// <returns>候補の枚数</returns>
        internal override int CountCandidates(CardPlayer player)
        {
            return Math.Min(Count, player.DeckCount);
        }

        /// <summary>デッキの上から数えた位置のカード</summary>
        /// <param name="player">使った人</param>
        /// <param name="index">上から何枚目か</param>
        /// <returns>そのカード</returns>
        internal override Card GetCandidate(CardPlayer player, int index)
        {
            return player.PeekDeckCard(index);
        }

        /// <summary>選んだカードを手札に加え、残りを指定の順でデッキの上に戻す</summary>
        /// <param name="player">使った人</param>
        /// <param name="count">見た枚数</param>
        /// <param name="pick">手札に加えるカードの位置</param>
        /// <param name="returnOrder">戻す残りのカードの位置を、戻したあとのデッキの上から順に並べたもの 見た札が 1 枚なら null でもよい</param>
        /// <returns>手札に加えたら true、手札が上限なら false</returns>
        internal override bool Take(CardPlayer player, int count, int pick, IReadOnlyList<int> returnOrder)
        {
            return player.TakeFromDeckTop(count, pick, returnOrder);
        }
    }
}
