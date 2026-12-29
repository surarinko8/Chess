using Chess.Core.Board;
using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// カード効果適用終了時 (<see cref="EffectTiming.CardEffectEnd"/>) に処理へ渡すもの カードの部品をすべて実行したあとに呼ぶ
    /// 「この手番に次に使う攻撃カードのダメージ +2」を使い切るなど、カードを使ったことに応じて欄を変える処理はここに書く
    /// </summary>
    public sealed class CardEffectEndArgs
    {
        /// <summary>盤</summary>
        public GameBoard Board { get; }

        /// <summary>カードを使ったプレイヤー</summary>
        public CardPlayer Player { get; }

        /// <summary>相手のプレイヤー</summary>
        public CardPlayer Opponent { get; }

        /// <summary>使ったカード</summary>
        public Card Card { get; }

        /// <summary>作る 作るのは試合のタイミング (Core の中) だけ</summary>
        /// <param name="board">盤</param>
        /// <param name="player">カードを使ったプレイヤー</param>
        /// <param name="opponent">相手のプレイヤー</param>
        /// <param name="card">使ったカード</param>
        internal CardEffectEndArgs(GameBoard board, CardPlayer player, CardPlayer opponent, Card card)
        {
            Board = board;
            Player = player;
            Opponent = opponent;
            Card = card;
        }
    }
}
