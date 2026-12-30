using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Pieces;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 移動終了時 (<see cref="EffectTiming.MoveEnd"/>) に処理へ渡すもの 駒は行き先に止まっている
    /// 「この手番に移動していれば」「相手が移動で使ったコスト」の記録や、罠の発動はここに書く
    /// </summary>
    public sealed class MoveEndArgs
    {
        /// <summary>盤</summary>
        public GameBoard Board { get; }

        /// <summary>手番のプレイヤー (動かした人)</summary>
        public CardPlayer Actor { get; }

        /// <summary>動いた駒の持ち主</summary>
        public CardPlayer Mover { get; }

        /// <summary>動いた駒</summary>
        public Piece Piece { get; }

        /// <summary>通常の移動かカードの移動か</summary>
        public MoveKind Kind { get; }

        /// <summary>動く前のマス</summary>
        public BoardPosition From { get; }

        /// <summary>止まったマス</summary>
        public BoardPosition Destination { get; }

        /// <summary>
        /// この移動で共用のコストから払った量 (移動開始時の処理で変わったあとの値) カードの移動では 0
        /// 追い風の「通常の移動にだけ使える残り」から払った分は含めない (使ったコストに数えない、ユーザーの判断、docs/decisions/0037)
        /// </summary>
        public int PaidCost { get; }

        /// <summary>作る 作るのは試合のタイミング (Core の中) だけ</summary>
        /// <param name="board">盤</param>
        /// <param name="actor">手番のプレイヤー</param>
        /// <param name="mover">動いた駒の持ち主</param>
        /// <param name="piece">動いた駒</param>
        /// <param name="kind">移動の種類</param>
        /// <param name="from">動く前のマス</param>
        /// <param name="destination">止まったマス</param>
        /// <param name="paidCost">払ったコスト</param>
        internal MoveEndArgs(GameBoard board, CardPlayer actor, CardPlayer mover, Piece piece, MoveKind kind,
            BoardPosition from, BoardPosition destination, int paidCost)
        {
            Board = board;
            Actor = actor;
            Mover = mover;
            Piece = piece;
            Kind = kind;
            From = from;
            Destination = destination;
            PaidCost = paidCost;
        }
    }
}
