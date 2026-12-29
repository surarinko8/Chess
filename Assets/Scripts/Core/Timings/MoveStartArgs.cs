using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Pieces;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 移動開始時 (<see cref="EffectTiming.MoveStart"/>) に処理へ渡すもの 処理はコスト (<see cref="Cost"/>) を書き換えたり、移動を断ったり (<see cref="Cancel"/>) できる
    /// 動けるマスの問い合わせ (Match.GetMoveOptions など) からも呼ぶので、処理は状態を変えない (docs/decisions/0025)
    /// 問い合わせのたびに作らないよう試合が 1 つを使い回すので、処理はこれを持ち続けない
    /// </summary>
    public sealed class MoveStartArgs
    {
        /// <summary>盤</summary>
        public GameBoard Board { get; private set; }

        /// <summary>手番のプレイヤー (動かした人) 相手の駒を動かすカードでは <see cref="Mover"/> と違う</summary>
        public CardPlayer Actor { get; private set; }

        /// <summary>動く駒の持ち主</summary>
        public CardPlayer Mover { get; private set; }

        /// <summary>動く駒</summary>
        public Piece Piece { get; private set; }

        /// <summary>通常の移動かカードの移動か</summary>
        public MoveKind Kind { get; private set; }

        /// <summary>動く前のマス</summary>
        public BoardPosition From { get; private set; }

        /// <summary>行き先のマス</summary>
        public BoardPosition Destination { get; private set; }

        /// <summary>
        /// 払う移動のコスト 一覧の前の処理が変えた値が次の処理に渡り、全部終わってから 0 で切る (docs/decisions/0025)
        /// カードの移動ではコストを払わないので 0 で、書き換えても使われない
        /// </summary>
        public int Cost { get; set; }

        /// <summary>移動を断ったか 断ったあとも一覧の残りの処理は呼ぶ</summary>
        public bool IsCanceled { get; private set; }

        /// <summary>試合が使い回すために、中身なしで作る</summary>
        internal MoveStartArgs()
        {
        }

        /// <summary>移動を断る 通常の移動にもカードの移動にも効く (くくり罠の「それ以上移動できない」など)</summary>
        public void Cancel()
        {
            IsCanceled = true;
        }

        /// <summary>中身を入れ直す 使い回すために試合のタイミングが呼ぶ</summary>
        /// <param name="board">盤</param>
        /// <param name="actor">手番のプレイヤー</param>
        /// <param name="mover">動く駒の持ち主</param>
        /// <param name="piece">動く駒</param>
        /// <param name="kind">移動の種類</param>
        /// <param name="from">動く前のマス</param>
        /// <param name="destination">行き先のマス</param>
        /// <param name="cost">元の移動のコスト</param>
        internal void Reset(GameBoard board, CardPlayer actor, CardPlayer mover, Piece piece, MoveKind kind,
            BoardPosition from, BoardPosition destination, int cost)
        {
            Board = board;
            Actor = actor;
            Mover = mover;
            Piece = piece;
            Kind = kind;
            From = from;
            Destination = destination;
            Cost = cost;
            IsCanceled = false;
        }
    }
}
