using Chess.Core.Board;
using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>
    /// カード使用時 (<see cref="EffectTiming.CardUse"/>) に処理へ渡すもの カードのコストを払う前に呼ぶ
    /// 処理はコスト (<see cref="Cost"/>) を書き換えたり、使用を断ったり (<see cref="Cancel"/>) できる
    /// このあとコストが足りずに使えないこともあるので、処理は状態を変えない (docs/decisions/0025) 状態を変える処理はカード効果適用終了時に書く
    /// 試合が 1 つを使い回すので、処理はこれを持ち続けない
    /// </summary>
    public sealed class CardUseArgs
    {
        /// <summary>盤</summary>
        public GameBoard Board { get; private set; }

        /// <summary>カードを使うプレイヤー</summary>
        public CardPlayer Player { get; private set; }

        /// <summary>相手のプレイヤー</summary>
        public CardPlayer Opponent { get; private set; }

        /// <summary>使うカード</summary>
        public Card Card { get; private set; }

        /// <summary>払うカードのコスト 一覧の前の処理が変えた値が次の処理に渡り、全部終わってから 0 で切る (docs/decisions/0025)</summary>
        public int Cost { get; set; }

        /// <summary>使用を断ったか 断ったあとも一覧の残りの処理は呼ぶ</summary>
        public bool IsCanceled { get; private set; }

        /// <summary>試合が使い回すために、中身なしで作る</summary>
        internal CardUseArgs()
        {
        }

        /// <summary>カードの使用を断る (女王の錠前の「移動補助カードを使えない」など)</summary>
        public void Cancel()
        {
            IsCanceled = true;
        }

        /// <summary>中身を入れ直す 使い回すために試合のタイミングが呼ぶ</summary>
        /// <param name="board">盤</param>
        /// <param name="player">カードを使うプレイヤー</param>
        /// <param name="opponent">相手のプレイヤー</param>
        /// <param name="card">使うカード</param>
        internal void Reset(GameBoard board, CardPlayer player, CardPlayer opponent, Card card)
        {
            Board = board;
            Player = player;
            Opponent = opponent;
            Card = card;
            Cost = card.Cost;
            IsCanceled = false;
        }
    }
}
