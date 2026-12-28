using System;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Core.Results;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 試合の結果の画面 (Issue #82) に出す値と、その表示用の文字列。
    /// 勝敗と理由 (<see cref="MatchResult"/>)、打ち切りのターン数、両者の体力の最低値を試合から写し取って持つ。
    /// 文言は仮 (見た目と文言は #99 で決める)。UnityEngine を使わないので Unity を起動せずにテストできる (docs/decisions/0010)。
    /// </summary>
    public readonly struct ResultState : IEquatable<ResultState>
    {
        /// <summary>勝敗の判定の結果。</summary>
        public MatchResult Result { get; }

        /// <summary>打ち切りのターン数。GameConfig から読んだ値で、ここでは決めない。</summary>
        public int TurnLimit { get; }

        /// <summary>1P の駒の、試合中の体力の最低値。</summary>
        public int Player1Lowest { get; }

        /// <summary>2P の駒の、試合中の体力の最低値。</summary>
        public int Player2Lowest { get; }

        /// <summary>値を指定して作る。</summary>
        /// <param name="result">勝敗の判定の結果。</param>
        /// <param name="turnLimit">打ち切りのターン数。</param>
        /// <param name="player1Lowest">1P の体力の最低値。</param>
        /// <param name="player2Lowest">2P の体力の最低値。</param>
        public ResultState(MatchResult result, int turnLimit, int player1Lowest, int player2Lowest)
        {
            Result = result;
            TurnLimit = turnLimit;
            Player1Lowest = player1Lowest;
            Player2Lowest = player2Lowest;
        }

        /// <summary>試合の今の結果を写し取る。値は読むだけで、試合は変えない。</summary>
        /// <param name="match">試合。</param>
        /// <returns>今の値。決着していなくても作れるが、表示するのは決着したときだけ。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="match"/> が null のとき。</exception>
        public static ResultState From(Match<Card> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            return new ResultState(
                match.Result, match.TurnLimit,
                match.GetPlayer(PlayerSide.Player1).Piece.Health.Lowest,
                match.GetPlayer(PlayerSide.Player2).Piece.Health.Lowest);
        }

        /// <summary>見出し (「1P の勝ち」「2P の勝ち」「引き分け」)。</summary>
        /// <returns>文字列。決着していなければ空。</returns>
        public string TitleText()
        {
            switch (Result.Outcome)
            {
                case MatchOutcome.Player1Won: return "1P の勝ち";
                case MatchOutcome.Player2Won: return "2P の勝ち";
                case MatchOutcome.Draw: return "引き分け";
                default: return string.Empty;
            }
        }

        /// <summary>理由の表示。体力 0 での決着か、打ち切りかで文が変わる。</summary>
        /// <returns>文字列。決着していなければ空。</returns>
        public string ReasonText()
        {
            switch (Result.Reason)
            {
                case MatchEndReason.PieceDefeated:
                    if (Result.Outcome == MatchOutcome.Draw) return "両方の駒の体力が同時に 0 になりました";
                    // 勝った側の相手の駒が倒れている
                    return Result.Outcome == MatchOutcome.Player1Won
                        ? "2P の駒の体力が 0 になりました"
                        : "1P の駒の体力が 0 になりました";
                case MatchEndReason.TurnLimit:
                    return Result.Outcome == MatchOutcome.Draw
                        ? $"{TurnLimit} ターンで決着せず、体力の最低値が同じでした"
                        : $"{TurnLimit} ターンで決着しなかったので、体力の最低値を比べました";
                default:
                    return string.Empty;
            }
        }

        /// <summary>比べた体力の最低値の表示。打ち切りのときだけ出し、体力 0 での決着では空。</summary>
        /// <returns>文字列。</returns>
        public string DetailText()
        {
            return Result.Reason == MatchEndReason.TurnLimit
                ? $"体力の最低値  1P: {Player1Lowest} / 2P: {Player2Lowest}"
                : string.Empty;
        }

        /// <summary>全部の値が等しいか。</summary>
        /// <param name="other">比べる値。</param>
        /// <returns>等しければ true。</returns>
        public bool Equals(ResultState other)
        {
            return Result.Outcome == other.Result.Outcome && Result.Reason == other.Result.Reason
                && TurnLimit == other.TurnLimit && Player1Lowest == other.Player1Lowest && Player2Lowest == other.Player2Lowest;
        }

        /// <summary>全部の値が等しいか。</summary>
        /// <param name="obj">比べるもの。</param>
        /// <returns>等しければ true。</returns>
        public override bool Equals(object obj) => obj is ResultState other && Equals(other);

        /// <summary>ハッシュ値。</summary>
        /// <returns>ハッシュ値。</returns>
        public override int GetHashCode()
        {
            return HashCode.Combine(Result.Outcome, Result.Reason, TurnLimit, Player1Lowest, Player2Lowest);
        }
    }
}
