using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;
using Chess.Core.Turns;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 「駒を選ぶと移動モードに入り、移動先のマスを選ぶと動く」という操作の状態 (Issue #25)。
    /// 入力の方法を知らず、選ばれたマスだけを受け取る (<see cref="ISquareSelectionHandler"/> を呼ぶ側が橋渡しする、docs/decisions/0011)。
    /// <para>
    /// 移動できるか・どのマスへ動けるかの判定は Core (<see cref="TurnActions"/>) に任せ、ここには書かない。
    /// ここが持つのは「今どの駒を選んでいるか」という操作の状態と、その遷移だけ。
    /// UnityEngine を使わないので、Tools/Presentation.Layout.Tests で Unity を起動せずにテストできる。
    /// </para>
    /// </summary>
    public sealed class MoveController
    {
        /// <summary>
        /// 移動の向きの一覧。Enum.GetValues は呼ぶたびに配列を作るので、移動のたびに作らないよう 1 つだけ持つ (docs/decisions/0013)。
        /// </summary>
        private static readonly Direction[] Directions = (Direction[])Enum.GetValues(typeof(Direction));

        /// <summary>
        /// 移動モードでないときの、空の移動先の一覧。読み取り専用で書き換えられないので、抜けるたびに作らず 1 つだけ持って使い回す (docs/decisions/0013)。
        /// </summary>
        private static readonly IReadOnlyList<BoardPosition> NoPositions = Array.AsReadOnly(Array.Empty<BoardPosition>());

        /// <summary>動かす盤。</summary>
        private readonly GameBoard board;

        /// <summary>コストの残り。</summary>
        private readonly TurnCost cost;

        /// <summary>移動できるマスの一覧。移動モードでないときは空。</summary>
        private IReadOnlyList<BoardPosition> movablePositions = NoPositions;

        /// <summary>操作するプレイヤー。</summary>
        private PlayerSide activePlayer;

        /// <summary>移動モードで選んでいる駒。移動モードでなければ null。</summary>
        public Piece SelectedPiece { get; private set; }

        /// <summary>選んでいる駒がいるマス。移動モードでなければ既定値。</summary>
        public BoardPosition SelectedPosition { get; private set; }

        /// <summary>移動モードか。</summary>
        public bool IsMoveMode => SelectedPiece != null;

        /// <summary>移動できるマスの一覧 (Core の <see cref="TurnActions.GetMovablePositions"/> の結果)。移動モードでなければ空。</summary>
        public IReadOnlyList<BoardPosition> MovablePositions => movablePositions;

        /// <summary>
        /// 操作するプレイヤー。自分の駒だけが選べる。
        /// 変えると、移動モードを抜ける (前のプレイヤーの選択を引き継がないため)。
        /// #23 のターン進行ができたら、ターンの切り替えに合わせて変える。
        /// </summary>
        public PlayerSide ActivePlayer
        {
            get => activePlayer;
            set
            {
                if (activePlayer == value) return;
                activePlayer = value;
                Cancel();
            }
        }

        /// <summary>盤とコストと操作するプレイヤーを指定して作る。</summary>
        /// <param name="board">動かす盤。</param>
        /// <param name="cost">コストの残り。</param>
        /// <param name="activePlayer">操作するプレイヤー。</param>
        /// <exception cref="ArgumentNullException"><paramref name="board"/> か <paramref name="cost"/> が null のとき。</exception>
        public MoveController(GameBoard board, TurnCost cost, PlayerSide activePlayer)
        {
            this.board = board ?? throw new ArgumentNullException(nameof(board));
            this.cost = cost ?? throw new ArgumentNullException(nameof(cost));
            this.activePlayer = activePlayer;
        }

        /// <summary>
        /// マスが選ばれたときの遷移。
        /// <list type="bullet">
        /// <item>移動モード中: 移動先のマスなら動く。同じ駒なら抜ける。別の自分の駒ならその駒に切り替える。それ以外のマスなら抜ける。</item>
        /// <item>移動モードでない: 自分の駒なら移動モードに入る。コスト不足・動ける先なしのときは入らない。それ以外は何もしない。</item>
        /// </list>
        /// </summary>
        /// <param name="position">選ばれたマス。盤の外の座標でも例外にならず、何もしない (移動モード中なら抜ける)。</param>
        /// <returns>何が起きたか。</returns>
        public SquareSelectionResult SelectSquare(BoardPosition position)
        {
            if (IsMoveMode)
            {
                // 移動先のマスを選んだなら動く。この確認は、Core が返した一覧との照合だけで、移動の可否は Core が決める
                if (Contains(movablePositions, position))
                {
                    return MoveSelectedPiece(position);
                }
                if (position == SelectedPosition)
                {
                    Cancel();
                    return SquareSelectionResult.Cancelled;
                }
                // 別の自分の駒を選んだときは、いったん抜けずに切り替える (選び直しのたびに2回クリックさせないため)
                if (board.TryGetPieceAt(position, out Piece other) && other.Owner == activePlayer)
                {
                    return TryEnterMoveMode(other, position);
                }
                Cancel();
                return SquareSelectionResult.Cancelled;
            }

            if (board.TryGetPieceAt(position, out Piece piece) && piece.Owner == activePlayer)
            {
                return TryEnterMoveMode(piece, position);
            }
            return SquareSelectionResult.Ignored;
        }

        /// <summary>移動モードを抜ける。移動モードでなければ何もしない。</summary>
        public void Cancel()
        {
            SelectedPiece = null;
            SelectedPosition = default;
            movablePositions = NoPositions;
        }

        /// <summary>
        /// 駒の移動モードに入る。移動できるマスは Core に問い合わせる。
        /// 空なら、コスト不足か動ける先がないかのどちらかなので、理由を分けて返す。
        /// </summary>
        /// <param name="piece">選んだ駒。</param>
        /// <param name="position">その駒のいるマス。</param>
        /// <returns>入れたら <see cref="SquareSelectionResult.EnteredMoveMode"/>。入れなければ理由。</returns>
        private SquareSelectionResult TryEnterMoveMode(Piece piece, BoardPosition position)
        {
            // 駒が盤上にいないときは、Core が例外を投げる (呼び出し側の誤り)。操作の側では例外にせず、選択を取り消す
            if (!board.TryGetPosition(piece, out _))
            {
                Cancel();
                return SquareSelectionResult.Cancelled;
            }
            IReadOnlyList<BoardPosition> positions = TurnActions.GetMovablePositions(board, cost, piece);
            if (positions.Count == 0)
            {
                // 切り替えのときに前の選択を残さない
                Cancel();
                return cost.CanPay(TurnActions.MoveCost)
                    ? SquareSelectionResult.NoDestination
                    : SquareSelectionResult.InsufficientCost;
            }
            SelectedPiece = piece;
            SelectedPosition = position;
            movablePositions = positions;
            return SquareSelectionResult.EnteredMoveMode;
        }

        /// <summary>
        /// 選んでいる駒を移動先へ動かし、移動モードを抜ける。向きは、選んでいる駒のマスと移動先の差から求める。
        /// 動かせたかは Core (<see cref="TurnActions.TryMove"/>) の結果で決め、動かせなかったとき (コストが尽きた、駒の位置が変わったなど) は Cancelled を返す。
        /// </summary>
        /// <param name="destination">移動先のマス (一覧に含まれるもの)。</param>
        /// <returns>動かせたら Moved、動かせなかったら Cancelled。</returns>
        private SquareSelectionResult MoveSelectedPiece(BoardPosition destination)
        {
            Piece piece = SelectedPiece;
            BoardPosition cachedFrom = SelectedPosition;
            Cancel();

            // 選んでから今までの間に、駒が外から動かされることがある (別の操作、CPU、オンライン)。
            // 覚えている位置から向きを求めると、今の位置から別のマスへ動かしてしまうので、動かす直前に今の位置を取り直し、違えば取り消す
            if (!board.TryGetPosition(piece, out BoardPosition from) || from != cachedFrom)
            {
                return SquareSelectionResult.Cancelled;
            }

            foreach (Direction direction in Directions)
            {
                if (from.Step(direction) == destination)
                {
                    return TurnActions.TryMove(board, cost, piece, direction)
                        ? SquareSelectionResult.Moved
                        : SquareSelectionResult.Cancelled;
                }
            }
            return SquareSelectionResult.Cancelled;
        }

        /// <summary>一覧にマスが含まれるか。</summary>
        /// <param name="positions">一覧。</param>
        /// <param name="position">探すマス。</param>
        /// <returns>含まれていれば true。</returns>
        private static bool Contains(IReadOnlyList<BoardPosition> positions, BoardPosition position)
        {
            for (int i = 0; i < positions.Count; i++)
            {
                if (positions[i] == position) return true;
            }
            return false;
        }
    }
}
