using System;
using Chess.Core.Board;
using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 盤のマス (<see cref="BoardPosition"/>) と、表示 (Unity) の空間での位置・向きの対応。
    /// ゲームのルールではなく、盤のモデル (Assets/Models/Board.fbx) の座標の取り決め (docs/decisions/0009) を表す。
    /// docs/decisions/0010 により、Core には置かず、UnityEngine を参照しない表示用の asmdef (Chess.Presentation.Layout) に置く。
    /// Unity の型を使わずに数値だけで計算するので、Tools/Presentation.Layout.Tests で Unity を起動せずにテストできる。
    /// <para>
    /// 0009 の取り決め: マス (列, 行) の中心は (列 × 1マスの大きさ, 0, 行 × 1マスの大きさ)。
    /// 列 (<see cref="BoardPosition.X"/>) が +X、行 (<see cref="BoardPosition.Y"/>) が +Z、マスの上面が Y=0。
    /// </para>
    /// </summary>
    public sealed class BoardLayout
    {
        /// <summary>
        /// 書き出した盤のモデルに合わせた配置。1マスの大きさは 1.25 (docs/decisions/0009)。
        /// Tools/blender/export_chess_models.py の SQUARE_SIZE を変えて書き出し直したら、ここも合わせる。
        /// </summary>
        public static BoardLayout Standard { get; } = new BoardLayout(1.25f);

        /// <summary>1マスの一辺の長さ (Unity の単位、1 = 1 m)。隣のマスの中心どうしの距離でもある。</summary>
        public float SquareSize { get; }

        /// <summary>1マスの大きさを指定して配置を作る。</summary>
        /// <param name="squareSize">1マスの一辺の長さ。正の有限値。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="squareSize"/> が 0 以下、NaN、無限大のとき。</exception>
        public BoardLayout(float squareSize)
        {
            // NaN は比較がすべて false になるので、「0 より大きい」を満たさないことで弾く
            if (!(squareSize > 0f) || float.IsInfinity(squareSize))
            {
                throw new ArgumentOutOfRangeException(nameof(squareSize), squareSize, "1マスの大きさは正の有限値でなければならない。");
            }
            SquareSize = squareSize;
        }

        /// <summary>
        /// マスの中心の位置を返す。高さ (Y) はマスの上面で、常に 0。
        /// 盤の範囲の判定はしない (範囲は GameBoard が持つ)。
        /// </summary>
        /// <param name="position">マスの座標。</param>
        /// <returns>中心の X (列の向き) と Z (行の向き)。</returns>
        public (float X, float Z) GetSquareCenter(BoardPosition position)
        {
            return (position.X * SquareSize, position.Y * SquareSize);
        }

        /// <summary>
        /// 盤の上の位置 (盤のローカル座標の X と Z) から、そこにあるマスを求める。<see cref="GetSquareCenter"/> の逆変換。
        /// クリックした点をマスに直すのに使う (Issue #25、docs/decisions/0011)。
        /// <para>
        /// 各マスは中心から ±(1マスの大きさ / 2) の正方形で、隣のマスとは境界で接する。
        /// 境界ちょうどの点は、座標が大きい側のマスに入れる (どのマスにも入らない・2つに入る、をなくすため、各マスを下限を含み上限を含まない範囲にする)。
        /// </para>
        /// </summary>
        /// <param name="x">盤のローカル座標の X (列の向き)。</param>
        /// <param name="z">盤のローカル座標の Z (行の向き)。</param>
        /// <param name="boardWidth">盤の列の数。</param>
        /// <param name="boardHeight">盤の行の数。</param>
        /// <param name="position">見つかったマス。見つからないときは既定値。</param>
        /// <returns>盤の中のマスなら true。盤の外、NaN・無限大、盤の広さが 0 以下のときは false。</returns>
        public bool TryGetSquareAt(float x, float z, int boardWidth, int boardHeight, out BoardPosition position)
        {
            position = default;
            if (boardWidth <= 0 || boardHeight <= 0) return false;

            // マスの中心が格子点なので、0.5 マス足してから切り捨てると、中心から ±0.5 マスの範囲が同じ整数になる。
            // float のまま int にキャストすると、非常に大きな値や NaN で結果が不定になるため、double で範囲を確かめてからキャストする。
            double column = Math.Floor(x / (double)SquareSize + 0.5);
            double row = Math.Floor(z / (double)SquareSize + 0.5);

            // NaN は比較がすべて false になるので、「範囲の中」を満たさないことで弾く
            if (!(column >= 0 && column < boardWidth && row >= 0 && row < boardHeight)) return false;

            position = new BoardPosition((int)column, (int)row);
            return true;
        }

        /// <summary>
        /// 駒のモデルを回さずに置いたときに、正面が向いている向き (Y 軸まわりの角度、度。+Z が 0 度で、上から見て時計回り)。
        /// 書き出した FBX (docs/decisions/0009) はナイトの顔が -Z を向いているので 180 度。
        /// モデルを書き出し直して正面の向きが変わったら、ここも合わせる。
        /// </summary>
        public const float PieceModelFrontYaw = 180f;

        /// <summary>
        /// 駒の正面が向く向き (Y 軸まわりの角度、度。+Z が 0 度)。
        /// 両プレイヤーは向かい合い、前方は相手のいる向き (docs/design/game-design.md の「盤と配置」) なので、
        /// 1P は +Z (0 度)、2P は -Z (180 度) を向く。1P を行 0 の側 (-Z 側) に置き、前方を行が増える向き (+Z) とする前提の、表示の取り決め。
        /// 持ち主から直接決めず、Core の前方 (PlayerSideExtensions.GetForward: 1P は Direction.Up、2P は Down) の向きから
        /// <see cref="GetYawOf"/> で角度を出すので、前方の取り決めは Core の1か所にある。
        /// </summary>
        /// <param name="owner">駒の持ち主。</param>
        /// <returns>正面が向く角度 (度)。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="owner"/> が定義されていない値のとき。</exception>
        public static float GetFacingYaw(PlayerSide owner)
        {
            // GetForward は定義されていない値でも Down を返すので、先に持ち主を検査して例外にする
            if (owner != PlayerSide.Player1 && owner != PlayerSide.Player2)
            {
                throw new ArgumentOutOfRangeException(nameof(owner), owner, "定義されていない持ち主。");
            }

            return GetYawOf(owner.GetForward());
        }

        /// <summary>
        /// 盤上の向きを、表示の Y 軸まわりの角度 (度。+Z が 0 度で、上から見て時計回り) にする。
        /// 盤の行 (Y) が増える向きが +Z、列 (X) が増える向きが +X (docs/decisions/0009)。
        /// </summary>
        /// <param name="direction">盤上の向き。</param>
        /// <returns>角度 (度)。Up は 0、Right は 90、Down は 180、Left は 270。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="direction"/> が定義されていない値のとき。</exception>
        public static float GetYawOf(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return 0f;
                case Direction.Right: return 90f;
                case Direction.Down: return 180f;
                case Direction.Left: return 270f;
                default: throw new ArgumentOutOfRangeException(nameof(direction), direction, "定義されていない向き。");
            }
        }

        /// <summary>
        /// 駒のモデルを置くときに、Y 軸まわりに回す角度 (度、0 以上 360 未満)。
        /// モデルの正面 (<see cref="PieceModelFrontYaw"/>) が <see cref="GetFacingYaw"/> の向きになるように回す。
        /// </summary>
        /// <param name="owner">駒の持ち主。</param>
        /// <returns>モデルの回転 (度)。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="owner"/> が定義されていない値のとき。</exception>
        public static float GetPieceModelYaw(PlayerSide owner)
        {
            // 引き算の結果は負になりうる (C# の % は符号を保つ) ので、負なら 360 を足して 0〜360 に収める
            float yaw = (GetFacingYaw(owner) - PieceModelFrontYaw) % 360f;
            return yaw < 0f ? yaw + 360f : yaw;
        }
    }
}
