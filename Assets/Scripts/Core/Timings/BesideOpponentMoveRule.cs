using Chess.Core.Board;

namespace Chess.Core.Timings
{
    /// <summary>
    /// 「最後に終えた移動が相手の駒の左右の隣で終わったか」の欄 (<see cref="Cards.CardPlayer.LastMoveEndedBesideOpponent"/>) を書いて戻す処理 (通りがけの一突き、#135)
    /// 欄 + タイミングの処理の形 (docs/decisions/0025) で既定の一覧に並べる 「その人の手番の値」なので、自分のターン開始時に戻す (docs/decisions/0032 の形)
    /// </summary>
    internal sealed class BesideOpponentMoveRule : TimingRule
    {
        /// <summary>手番の人が自分の駒を動かしたら、止まったマスが相手の駒の左右の隣かを書く (移動のたびに書き換える)</summary>
        /// <param name="args">動いた駒と止まったマス</param>
        public override void OnMoveEnd(MoveEndArgs args)
        {
            // 通常の移動もカードの移動も数えるので、移動の種類では分けない (ユーザーの判断、docs/decisions/0037)
            // 相手のカードで動かされた駒 (動かした人と持ち主が違う) は、その駒の持ち主の手番の移動ではないので書かない
            if (!ReferenceEquals(args.Actor, args.Mover))
            {
                return;
            }
            args.Actor.RecordLastMoveBesideOpponent(IsOpponentAt(args, 1) || IsOpponentAt(args, -1));
        }

        /// <summary>手番を始める人の欄を戻す 相手の手番のあいだは残し、相手から「直前の手番の値」として読めるようにする</summary>
        /// <param name="args">手番を始めるプレイヤー</param>
        public override void OnTurnStart(TurnTimingArgs args)
        {
            args.Player.RecordLastMoveBesideOpponent(false);
        }

        /// <summary>止まったマスから横に dx ずれたマスに、相手の駒がいるか</summary>
        /// <param name="args">動いた駒と止まったマス</param>
        /// <param name="dx">横のずれ 左右の隣は盤の横の向きなので、持ち主によらない</param>
        /// <returns>相手の駒がいれば true</returns>
        private static bool IsOpponentAt(MoveEndArgs args, int dx)
        {
            var square = new BoardPosition(args.Destination.X + dx, args.Destination.Y);
            return args.Board.TryGetPieceAt(square, out var other) && other.Owner != args.Piece.Owner;
        }
    }
}
