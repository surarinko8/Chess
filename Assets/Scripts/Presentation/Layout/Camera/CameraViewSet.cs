using System;
using Chess.Core.Pieces;

namespace Chess.Presentation.Layout
{
    /// <summary>
    /// 視点の種類ごとの位置と向き。盤の大きさと 1 マスの大きさから決める (Issue #41)。
    /// 値は見た目の調整用 (仕様ではない) で、インスペクターでも上書きできる。
    /// </summary>
    public sealed class CameraViewSet
    {
        /// <summary>斜め見下ろしの下向きの角度 (度)。Board.unity のカメラの初期値に合わせた。</summary>
        public const float ObliquePitch = 35f;

        /// <summary>斜め見下ろしの高さ。</summary>
        public const float ObliqueHeight = 7f;

        /// <summary>真上の視点の高さの、盤の長いほうの辺に対する倍率。縦の画角 45 度で盤の全体と余白が収まる大きさ。</summary>
        public const float TopDownHeightPerBoardSide = 1.6f;

        /// <summary>斜め見下ろしの視点。</summary>
        private readonly CameraPose oblique;

        /// <summary>真上の視点。</summary>
        private readonly CameraPose topDown;

        /// <summary>2つの視点を指定して作る。</summary>
        /// <param name="oblique">斜め見下ろしの視点。</param>
        /// <param name="topDown">真上の視点。</param>
        public CameraViewSet(CameraPose oblique, CameraPose topDown)
        {
            this.oblique = oblique;
            this.topDown = topDown;
        }

        /// <summary>盤の大きさから、既定の2つの視点を作る。</summary>
        /// <param name="layout">盤の表示の取り決め。</param>
        /// <param name="boardWidth">盤の幅 (マス)。</param>
        /// <param name="boardHeight">盤の高さ (マス)。</param>
        /// <returns>視点の組。</returns>
        public static CameraViewSet ForBoard(BoardLayout layout, int boardWidth, int boardHeight)
        {
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            float centerX = (boardWidth - 1) / 2f * layout.SquareSize;
            float centerZ = (boardHeight - 1) / 2f * layout.SquareSize;
            float longSide = Math.Max(boardWidth, boardHeight) * layout.SquareSize;

            // 斜めの視点は、視線が盤の中心 (Z) に届くよう、中心から視線の水平距離だけ手前に置く
            double pitchRadians = ObliquePitch * Math.PI / 180.0;
            float obliqueZ = centerZ - (float)(ObliqueHeight / Math.Tan(pitchRadians));

            return new CameraViewSet(
                new CameraPose(centerX, ObliqueHeight, obliqueZ, ObliquePitch, 0f),
                new CameraPose(centerX, longSide * TopDownHeightPerBoardSide, centerZ, 90f, 0f));
        }

        /// <summary>
        /// 盤の大きさと見る人から、既定の2つの視点を作る (Issue #145)。2P は 1P の視点を盤の中心のまわりに半周回した、反対側からの視点。
        /// </summary>
        /// <param name="layout">盤の表示の取り決め。</param>
        /// <param name="boardWidth">盤の幅 (マス)。</param>
        /// <param name="boardHeight">盤の高さ (マス)。</param>
        /// <param name="viewer">見る人。</param>
        /// <returns>視点の組。</returns>
        public static CameraViewSet ForBoard(BoardLayout layout, int boardWidth, int boardHeight, PlayerSide viewer)
        {
            CameraViewSet player1 = ForBoard(layout, boardWidth, boardHeight);
            if (viewer != PlayerSide.Player2) return player1;
            float centerX = (boardWidth - 1) / 2f * layout.SquareSize;
            float centerZ = (boardHeight - 1) / 2f * layout.SquareSize;
            return new CameraViewSet(
                player1.oblique.RotatedHalfTurn(centerX, centerZ),
                player1.topDown.RotatedHalfTurn(centerX, centerZ));
        }

        /// <summary>種類に応じた視点を返す。</summary>
        /// <param name="kind">視点の種類。</param>
        /// <returns>位置と向き。</returns>
        public CameraPose Get(CameraViewKind kind)
        {
            return kind == CameraViewKind.TopDown ? topDown : oblique;
        }
    }
}
