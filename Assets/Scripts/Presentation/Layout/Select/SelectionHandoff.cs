using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 駒の選択のシーンから盤のシーンへ、選んだ駒の組み合わせを渡す受け皿 (Issue #83、docs/decisions/0027)
    /// 渡した組み合わせは 1 回だけ受け取れて、受け取ると消える 何も渡されていなければ受け取れないので、
    /// 盤のシーンを単独で開いたときは受け取れず、今までどおり既定の駒で動く
    /// </summary>
    public sealed class SelectionHandoff
    {
        /// <summary>渡された 1P の駒</summary>
        private PieceKind player1;

        /// <summary>渡された 2P の駒</summary>
        private PieceKind player2;

        /// <summary>受け取られていない組み合わせがあるか</summary>
        public bool HasPending { get; private set; }

        /// <summary>組み合わせを渡す 受け取られていないものがあれば、これで置き換える</summary>
        /// <param name="first">1P の駒</param>
        /// <param name="second">2P の駒</param>
        public void Submit(PieceKind first, PieceKind second)
        {
            player1 = first;
            player2 = second;
            HasPending = true;
        }

        /// <summary>渡された組み合わせを受け取り、消す</summary>
        /// <param name="first">1P の駒 受け取れなかったときは既定値</param>
        /// <param name="second">2P の駒 受け取れなかったときは既定値</param>
        /// <returns>受け取れたら true</returns>
        public bool TryConsume(out PieceKind first, out PieceKind second)
        {
            first = player1;
            second = player2;
            if (!HasPending) return false;
            HasPending = false;
            return true;
        }
    }
}
