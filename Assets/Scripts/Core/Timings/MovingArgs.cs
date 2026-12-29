using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Pieces;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 移動中 (<see cref="EffectTiming.Moving"/>) に処理へ渡すもの 入ったマスごとに呼ぶ (行き先を含む、docs/decisions/0025)
    /// 呼ぶときには駒は既にそのマスにいる 処理は移動を止めない (罠は「止まると」発動するので移動終了時に書く)
    /// </summary>
    public sealed class MovingArgs
    {
        /// <summary>盤</summary>
        public GameBoard Board { get; }

        /// <summary>手番のプレイヤー (動かした人)</summary>
        public CardPlayer Actor { get; }

        /// <summary>動く駒の持ち主</summary>
        public CardPlayer Mover { get; }

        /// <summary>動く駒</summary>
        public Piece Piece { get; }

        /// <summary>通常の移動かカードの移動か</summary>
        public MoveKind Kind { get; }

        /// <summary>入ったマス</summary>
        public BoardPosition Square { get; }

        /// <summary>作る 作るのは試合のタイミング (Core の中) だけ</summary>
        /// <param name="board">盤</param>
        /// <param name="actor">手番のプレイヤー</param>
        /// <param name="mover">動く駒の持ち主</param>
        /// <param name="piece">動く駒</param>
        /// <param name="kind">移動の種類</param>
        /// <param name="square">入ったマス</param>
        internal MovingArgs(GameBoard board, CardPlayer actor, CardPlayer mover, Piece piece, MoveKind kind, BoardPosition square)
        {
            Board = board;
            Actor = actor;
            Mover = mover;
            Piece = piece;
            Kind = kind;
            Square = square;
        }
    }
}
