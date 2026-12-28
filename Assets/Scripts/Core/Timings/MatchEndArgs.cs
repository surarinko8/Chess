using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Results;

namespace Chess.Core.Timings
{
    /// <summary>試合終了時 (<see cref="EffectTiming.MatchEnd"/>) に処理へ渡すもの</summary>
    public sealed class MatchEndArgs
    {
        /// <summary>盤</summary>
        public GameBoard Board { get; }

        /// <summary>先攻のプレイヤー</summary>
        public CardPlayer FirstPlayer { get; }

        /// <summary>後攻のプレイヤー</summary>
        public CardPlayer SecondPlayer { get; }

        /// <summary>決まった勝敗</summary>
        public MatchResult Result { get; }

        /// <summary>作る 作るのは試合のタイミング (Core の中) だけ</summary>
        /// <param name="board">盤</param>
        /// <param name="firstPlayer">先攻のプレイヤー</param>
        /// <param name="secondPlayer">後攻のプレイヤー</param>
        /// <param name="result">決まった勝敗</param>
        internal MatchEndArgs(GameBoard board, CardPlayer firstPlayer, CardPlayer secondPlayer, MatchResult result)
        {
            Board = board;
            FirstPlayer = firstPlayer;
            SecondPlayer = secondPlayer;
            Result = result;
        }
    }
}
