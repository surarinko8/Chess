using System;
using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 「手前の列のマスを選ぶと、順番に駒が置かれる」という初期配置の操作の状態 (Issue #54)。
    /// 入力の方法を知らず、選ばれたマスだけを受け取る (docs/decisions/0011)。
    /// <para>
    /// 置けるかの判定は Core (<see cref="GameBoard.TryPlaceInitial"/>) に任せる。ここが持つのは「次に置く駒はどれか」という順番だけ。
    /// 置く順番 (駒の一覧の並び) と、置く駒を誰がどう決めるか (#27) は呼び出し側が決める。
    /// 置く順番と相手の配置の見え方は #8 が未決定のため、仮に「一覧の順に置き、互いの配置が見える」(盤を共有する) ものとして動く。
    /// UnityEngine を使わないので、Tools/Presentation.Layout.Tests で Unity を起動せずにテストできる。
    /// </para>
    /// </summary>
    public sealed class PlacementController
    {
        /// <summary>置く盤。</summary>
        private readonly GameBoard board;

        /// <summary>置く駒を、置く順に並べたもの。</summary>
        private readonly IReadOnlyList<Piece> pieces;

        /// <summary>置けるマス。次の人に替わるときに作り直す (置くたびにしか作らず、クリックのたびには作らない)。</summary>
        private readonly List<BoardPosition> placeablePositions = new List<BoardPosition>();

        /// <summary>バッファの読み取り専用の包み。外へ出す用に 1 つだけ作る。</summary>
        private readonly IReadOnlyList<BoardPosition> placeablePositionsView;

        /// <summary>次に置く駒の、<see cref="pieces"/> の中の位置。</summary>
        private int index;

        /// <summary>次に置く駒。すべて置いたら null。</summary>
        public Piece CurrentPiece => index < pieces.Count ? pieces[index] : null;

        /// <summary>次に置くプレイヤー。すべて置いたあとは意味を持たない (<see cref="IsComplete"/> を先に見る)。</summary>
        public PlayerSide CurrentPlayer => CurrentPiece != null ? CurrentPiece.Owner : PlayerSide.Player1;

        /// <summary>初期配置が終わったか。</summary>
        public bool IsComplete => index >= pieces.Count;

        /// <summary>今の人が置けるマス (自分の手前の列で、駒がいないマス)。強調表示に使う。終わったあとは空。</summary>
        public IReadOnlyList<BoardPosition> PlaceablePositions => placeablePositionsView;

        /// <summary>盤と、置く駒の順番を指定して作る。</summary>
        /// <param name="board">置く盤。</param>
        /// <param name="pieces">置く駒を、置く順に並べたもの。</param>
        /// <exception cref="ArgumentNullException"><paramref name="board"/> か <paramref name="pieces"/> が null のとき。</exception>
        public PlacementController(GameBoard board, IReadOnlyList<Piece> pieces)
        {
            this.board = board ?? throw new ArgumentNullException(nameof(board));
            this.pieces = pieces ?? throw new ArgumentNullException(nameof(pieces));
            placeablePositionsView = placeablePositions.AsReadOnly();
            RefreshPlaceable();
        }

        /// <summary>
        /// マスが選ばれたとき、今の駒を置く。置けるかは Core に任せ、置けたら次の駒へ進む。
        /// </summary>
        /// <param name="position">選ばれたマス。盤の外でも例外にならない。</param>
        /// <returns>何が起きたか。</returns>
        public PlacementResult SelectSquare(BoardPosition position)
        {
            Piece piece = CurrentPiece;
            if (piece == null) return PlacementResult.Ignored;

            // TryPlaceInitial は X だけを受け取り、行は持ち主の手前の列に決める。
            // そのため手前の列以外のマス (Y が違う) を選んだときに同じ X の手前に置いてしまわないよう、行は先に確かめる
            if (position.Y != piece.Owner.GetHomeRow(board.Height) || !board.TryPlaceInitial(piece, position.X))
            {
                return PlacementResult.Rejected;
            }

            index++;
            RefreshPlaceable();
            return IsComplete ? PlacementResult.Completed : PlacementResult.Placed;
        }

        /// <summary>盤の外が選ばれたとき。初期配置には取り消す選択がないので、何もしない。</summary>
        public void OnSelectionCleared()
        {
        }

        /// <summary>今の人の手前の列から、駒がいないマスを集め直す。</summary>
        private void RefreshPlaceable()
        {
            placeablePositions.Clear();
            Piece piece = CurrentPiece;
            if (piece == null) return;
            int row = piece.Owner.GetHomeRow(board.Height);
            for (int x = 0; x < board.Width; x++)
            {
                var position = new BoardPosition(x, row);
                if (!board.TryGetPieceAt(position, out _)) placeablePositions.Add(position);
            }
        }
    }
}
