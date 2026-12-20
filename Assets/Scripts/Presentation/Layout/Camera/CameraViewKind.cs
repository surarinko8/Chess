namespace Chess.Presentation.Layout
{
    /// <summary>
    /// カメラの視点の種類 (Issue #41)。普段は斜めに見下ろし、マスを指定するときなどは真上から見る (Issue #15)。
    /// </summary>
    public enum CameraViewKind
    {
        /// <summary>盤の手前から斜めに見下ろす、普段の視点。</summary>
        Oblique,

        /// <summary>盤の中心の真上から真下を見る視点。</summary>
        TopDown
    }
}
