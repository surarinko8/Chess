using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Pieces;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 回復したとき (<see cref="EffectTiming.Healed"/>) に処理へ渡すもの 体力が実際に増えたときだけ呼ぶ (満タンで増えなかったときは呼ばない、docs/decisions/0025)
    /// </summary>
    public sealed class HealedArgs
    {
        /// <summary>盤</summary>
        public GameBoard Board { get; }

        /// <summary>回復した駒の持ち主</summary>
        public CardPlayer Player { get; }

        /// <summary>回復した駒</summary>
        public Piece Piece { get; }

        /// <summary>実際に増えた量 (上限で切ったあと) 1 以上</summary>
        public int Amount { get; }

        /// <summary>回復のもとになったカード カードによらない回復 (建造物など) では null</summary>
        public Card Card { get; }

        /// <summary>作る 作るのは試合のタイミング (Core の中) だけ</summary>
        /// <param name="board">盤</param>
        /// <param name="player">回復した駒の持ち主</param>
        /// <param name="piece">回復した駒</param>
        /// <param name="amount">実際に増えた量</param>
        /// <param name="card">もとになったカード なければ null</param>
        internal HealedArgs(GameBoard board, CardPlayer player, Piece piece, int amount, Card card)
        {
            Board = board;
            Player = player;
            Piece = piece;
            Amount = amount;
            Card = card;
        }
    }
}
