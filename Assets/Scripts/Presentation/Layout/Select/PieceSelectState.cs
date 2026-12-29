using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 駒の選択の画面 (Issue #83) で、1P と 2P が今選んでいる駒を持つ
    /// 1 つの画面で両者が同時に選び、両方決まったら対戦を始められる (docs/decisions/0027)
    /// 同じ駒を両者が選んでもよい (仕様の決定ログ) UnityEngine を使わないので Unity を起動せずにテストできる (docs/decisions/0010)
    /// </summary>
    public sealed class PieceSelectState
    {
        /// <summary>1P が選んだ駒 まだなら null</summary>
        private PieceKind? player1;

        /// <summary>2P が選んだ駒 まだなら null</summary>
        private PieceKind? player2;

        /// <summary>両者とも選び終えて、対戦を始められるか</summary>
        public bool IsReady => player1.HasValue && player2.HasValue;

        /// <summary>選んだ駒を返す</summary>
        /// <param name="side">プレイヤー</param>
        /// <returns>選んだ駒 まだなら null</returns>
        public PieceKind? Get(PlayerSide side) => side == PlayerSide.Player1 ? player1 : player2;

        /// <summary>駒を選ぶ 選び直したときは後の選択に替わる</summary>
        /// <param name="side">選ぶプレイヤー</param>
        /// <param name="kind">選んだ駒 選べる駒の一覧にあるもの</param>
        /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="kind"/> が選べる駒にないとき</exception>
        public void Select(PlayerSide side, PieceKind kind)
        {
            // 一覧にない値を持たせないため、紹介を引いて確かめる
            PieceCatalog.Get(kind);
            if (side == PlayerSide.Player1) player1 = kind;
            else player2 = kind;
        }

        /// <summary>両者の選択を消す</summary>
        public void Clear()
        {
            player1 = null;
            player2 = null;
        }
    }
}
