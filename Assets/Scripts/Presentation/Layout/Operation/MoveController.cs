using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Moves;
using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 「駒を選ぶと移動モードに入り、移動先のマスを選ぶと動く」という操作の状態 (Issue #25)。
    /// 入力の方法を知らず、選ばれたマスだけを受け取る (<see cref="ISquareSelectionHandler"/> を呼ぶ側が橋渡しする、docs/decisions/0011)。
    /// <para>
    /// 盤とコストを直接触らず、試合 (<see cref="Match{TCard}"/>) を通して移動できるマスを求め、移動する (docs/decisions/0019、#73)。
    /// 手番か・試合が終わっていないか・どのマスへ動けるか・コストが足りるかの判定は Core に任せ、ここには書かない。
    /// ここが持つのは「今どの駒を選んでいるか」という操作の状態と、その遷移だけ。
    /// 選べるのは手番の人の駒 (試合が動かす駒) だけで、操作した人はその駒の持ち主として試合に渡す。
    /// 移動先は駒の種類ごとの規則で決まる行き先 (残りのコストで払えるもの) で、選んだ行き先をそのまま試合に渡して動かす (#89、docs/decisions/0021)。
    /// 行き先ごとのコストの表示と、払えない行き先の見分けは #91 で足す。
    /// UnityEngine を使わないので、Tools/Presentation.Layout.Tests で Unity を起動せずにテストできる。
    /// </para>
    /// </summary>
    public sealed class MoveController
    {
        /// <summary>操作する試合。盤とコストと手番はここから読み、変更はここの操作を通す。</summary>
        private readonly Match<Card> match;

        /// <summary>Core が移動先を書き込むバッファ。クリックのたびに作らず使い回す (docs/decisions/0016)。移動モードでないときは空。</summary>
        private readonly List<BoardPosition> movablePositions = new List<BoardPosition>();

        /// <summary>バッファの読み取り専用の包み。外へ出す用に 1 つだけ作り、バッファの変更がそのまま見える。</summary>
        private readonly IReadOnlyList<BoardPosition> movablePositionsView;

        /// <summary>
        /// 払えない行き先も含めた一覧を受け取る作業用のバッファ。動けるマスがないときに、理由 (コスト不足か、行き先がないか) を見分けるのに使う。
        /// クリックのたびに作らず使い回す (docs/decisions/0016)。使い終わったら空にする。
        /// </summary>
        private readonly List<MoveOption> moveOptions = new List<MoveOption>();

        /// <summary>移動モードで選んでいる駒。移動モードでなければ null。</summary>
        public Piece SelectedPiece { get; private set; }

        /// <summary>選んでいる駒がいるマス。移動モードでなければ既定値。</summary>
        public BoardPosition SelectedPosition { get; private set; }

        /// <summary>移動モードか。</summary>
        public bool IsMoveMode => SelectedPiece != null;

        /// <summary>移動できるマスの一覧 (Core の <see cref="Match{TCard}.GetMovablePositions"/> の結果)。移動モードでなければ空。</summary>
        public IReadOnlyList<BoardPosition> MovablePositions => movablePositionsView;

        /// <summary>
        /// 操作するプレイヤー。試合の手番の人 (<see cref="Match{TCard}.ActivePlayer"/>) で、その人の駒だけが選べる。
        /// 手番が替わったあとは、前の手番の選択を引き継がない (次にマスが選ばれたときに移動モードを抜ける)。
        /// </summary>
        public PlayerSide ActivePlayer => match.ActivePlayer;

        /// <summary>試合を指定して作る。</summary>
        /// <param name="match">操作する試合。</param>
        /// <exception cref="ArgumentNullException"><paramref name="match"/> が null のとき。</exception>
        public MoveController(Match<Card> match)
        {
            this.match = match ?? throw new ArgumentNullException(nameof(match));
            movablePositionsView = movablePositions.AsReadOnly();
        }

        /// <summary>
        /// マスが選ばれたときの遷移。
        /// <list type="bullet">
        /// <item>移動モード中: 移動先のマスなら動く。それ以外のマス (同じ駒、敵の駒、空のマスなど) なら抜ける。</item>
        /// <item>移動モードでない: 手番の人の駒なら移動モードに入る。コスト不足・動ける先なしのときは入らない。それ以外は何もしない。</item>
        /// <item>試合の前後は、移動モードに入らない。</item>
        /// </list>
        /// </summary>
        /// <param name="position">選ばれたマス。盤の外の座標でも例外にならず、何もしない (移動モード中なら抜ける)。</param>
        /// <returns>何が起きたか。</returns>
        public SquareSelectionResult SelectSquare(BoardPosition position)
        {
            // 選んだあとに手番が替わったときは、前の手番の選択を残さない (操作するプレイヤーを替えたときに抜けていた #25 の動きと同じ)。
            // 抜けたうえで、今のクリックを新しい手番の人の操作として扱う
            if (IsMoveMode && SelectedPiece != ActivePiece())
            {
                Cancel();
            }

            if (IsMoveMode)
            {
                // 移動先のマスを選んだなら動く。この確認は、Core が返した一覧との照合だけで、移動の可否は Core が決める
                if (Contains(movablePositions, position))
                {
                    return MoveSelectedPiece(position);
                }
                // 同じ駒・敵の駒・空のマスのどれでも抜ける (各プレイヤーの駒は 1 つなので、別の自分の駒への切り替えはない)
                Cancel();
                return SquareSelectionResult.Cancelled;
            }

            Piece active = ActivePiece();
            if (active != null && match.Board.TryGetPieceAt(position, out Piece piece) && piece == active)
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
            movablePositions.Clear();
        }

        /// <summary>
        /// 今選べる駒 (手番の人の駒) を返す。試合の前後は選べる駒がないので null。
        /// 盤上の駒の持ち主ではなく試合の駒で決めるのは、試合が動かすのは各プレイヤーの駒 1 つだけで、
        /// 別の駒を選ばせると動かす駒を取り違えるため。
        /// </summary>
        /// <returns>手番の人の駒。選べないときは null。</returns>
        private Piece ActivePiece()
        {
            if (!match.IsStarted || match.IsOver) return null;
            return match.GetPlayer(match.ActivePlayer).Piece;
        }

        /// <summary>
        /// 駒の移動モードに入る。移動できるマスは試合に問い合わせる。
        /// 空なら、コスト不足か動ける先がないかのどちらかなので、理由を分けて返す。
        /// 払えない行き先も含めた一覧が空でなければ、行き先はあるのにコストが足りない (コストの比べ方は Core に任せ、ここでは件数だけを見る)。
        /// </summary>
        /// <param name="piece">選んだ駒 (手番の人の駒)。</param>
        /// <param name="position">その駒のいるマス。</param>
        /// <returns>入れたら <see cref="SquareSelectionResult.EnteredMoveMode"/>。入れなければ理由。</returns>
        private SquareSelectionResult TryEnterMoveMode(Piece piece, BoardPosition position)
        {
            match.GetMovablePositions(movablePositions);
            if (movablePositions.Count == 0)
            {
                // 前の選択を残さない
                Cancel();
                match.GetMoveOptions(moveOptions);
                bool hasDestination = moveOptions.Count > 0;
                moveOptions.Clear();
                return hasDestination
                    ? SquareSelectionResult.InsufficientCost
                    : SquareSelectionResult.NoDestination;
            }
            SelectedPiece = piece;
            SelectedPosition = position;
            return SquareSelectionResult.EnteredMoveMode;
        }

        /// <summary>
        /// 選んでいる駒を移動先へ動かし、移動モードを抜ける。移動先は行き先として試合に渡す (#89)。
        /// 動かせたかは試合 (<see cref="Match{TCard}.TryMoveTo"/>) の結果で決め、動かせなかったとき
        /// (コストが尽きた、駒の位置が変わった、試合が終わったなど) は Cancelled を返す。
        /// </summary>
        /// <param name="destination">移動先のマス (一覧に含まれるもの)。</param>
        /// <returns>動かせたら Moved、動かせなかったら Cancelled。</returns>
        private SquareSelectionResult MoveSelectedPiece(BoardPosition destination)
        {
            Piece piece = SelectedPiece;
            BoardPosition cachedFrom = SelectedPosition;
            Cancel();

            // 選んでから今までの間に、駒が外から動かされることがある (別の操作、CPU、オンライン)。
            // 光らせた移動先とそのコストは選んだときの位置から求めたもので、今の位置からは意味が変わるので、動かす直前に今の位置を取り直し、違えば取り消す
            if (!match.Board.TryGetPosition(piece, out BoardPosition from) || from != cachedFrom)
            {
                return SquareSelectionResult.Cancelled;
            }

            // 操作した人は選んだ駒の持ち主。手番でない・試合が終わった・コストが尽きたなどは試合が断る
            return match.TryMoveTo(piece.Owner, destination) == MatchActionResult.Success
                ? SquareSelectionResult.Moved
                : SquareSelectionResult.Cancelled;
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
