using Chess.Core.Board;
using Chess.Core.Cards;

namespace Chess.Core.Timings
{
    /// <summary>試合開始時 (<see cref="EffectTiming.MatchStart"/>) に処理へ渡すもの</summary>
    public sealed class MatchTimingArgs
    {
        /// <summary>盤</summary>
        public GameBoard Board { get; }

        /// <summary>先攻のプレイヤー</summary>
        public CardPlayer FirstPlayer { get; }

        /// <summary>後攻のプレイヤー</summary>
        public CardPlayer SecondPlayer { get; }

        /// <summary>作る 作るのは試合のタイミング (Core の中) だけ</summary>
        /// <param name="board">盤</param>
        /// <param name="firstPlayer">先攻のプレイヤー</param>
        /// <param name="secondPlayer">後攻のプレイヤー</param>
        internal MatchTimingArgs(GameBoard board, CardPlayer firstPlayer, CardPlayer secondPlayer)
        {
            Board = board;
            FirstPlayer = firstPlayer;
            SecondPlayer = secondPlayer;
        }
    }
}
