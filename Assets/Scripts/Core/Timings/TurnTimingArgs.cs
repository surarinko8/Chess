using Chess.Core.Board;
using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>ターン開始時とターン終了時 (<see cref="EffectTiming.TurnStart"/>、<see cref="EffectTiming.TurnEnd"/>) に処理へ渡すもの</summary>
    public sealed class TurnTimingArgs
    {
        /// <summary>盤</summary>
        public GameBoard Board { get; }

        /// <summary>手番を始める (終える) プレイヤー</summary>
        public CardPlayer Player { get; }

        /// <summary>相手のプレイヤー</summary>
        public CardPlayer Opponent { get; }

        /// <summary>ターン番号 (1 から) 各自の何回目の手番かと同じ</summary>
        public int TurnNumber { get; }

        /// <summary>作る 作るのは試合のタイミング (Core の中) だけ</summary>
        /// <param name="board">盤</param>
        /// <param name="player">手番のプレイヤー</param>
        /// <param name="opponent">相手のプレイヤー</param>
        /// <param name="turnNumber">ターン番号</param>
        internal TurnTimingArgs(GameBoard board, CardPlayer player, CardPlayer opponent, int turnNumber)
        {
            Board = board;
            Player = player;
            Opponent = opponent;
            TurnNumber = turnNumber;
        }
    }
}
