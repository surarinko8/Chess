using Chess.Presentation.Layout;
using TMPro;
using UnityEngine;

namespace Chess.Presentation.Ui
{
    /// <summary>
    /// 対戦中の常時表示 (HUD): 手番、ターン数、手番の人の残りコスト、両者の体力を出す (Issue #81)。docs/decisions/0023 により、MatchSession が操作の結果を反映するときに呼ばれる。
    /// <para>
    /// docs/decisions/0013、0017 により、Canvas と文字は Prefab (Assets/Prefabs/Ui/HudUi.prefab) に置いておき、
    /// ここでは文字の差し替えと Canvas の表示・非表示だけを行う。Canvas はコードで組み立てない。
    /// docs/decisions/0012 により、毎フレームの処理 (Update) は持たない。表示を直すのは、試合の持ち主 (MatchSession) が
    /// 操作の結果を反映するときに <see cref="Show"/> を呼んだときだけで、前回と同じ値なら何もしない。
    /// 文字列の組み立ては <see cref="HudState"/> (Presentation/Layout) が行う。
    /// </para>
    /// <para>
    /// UI は Screen Space - Camera の Canvas に TextMeshPro で出す (docs/architecture.md。スクリーンショットに写るため)。
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudView : MonoBehaviour
    {
        /// <summary>HUD の Canvas (Screen Space - Camera)。試合がないあいだは無効にしておく。</summary>
        [SerializeField]
        private Canvas canvas;

        /// <summary>手番の文字 (「手番: 1P (白)」)。</summary>
        [SerializeField]
        private TMP_Text activeText;

        /// <summary>ターン数の文字 (「ターン 3 / 15」)。</summary>
        [SerializeField]
        private TMP_Text turnText;

        /// <summary>手番の人の残りコストの文字。</summary>
        [SerializeField]
        private TMP_Text costText;

        /// <summary>1P の体力の文字。</summary>
        [SerializeField]
        private TMP_Text player1HealthText;

        /// <summary>2P の体力の文字。</summary>
        [SerializeField]
        private TMP_Text player2HealthText;

        /// <summary>前回に表示した値。表示していないあいだは <see cref="hasShown"/> が false。</summary>
        private HudState lastShown;

        /// <summary>値を表示しているか。</summary>
        private bool hasShown;

        /// <summary>
        /// 値を表示する。前回と同じ値なら文字を直さない (値が変わったときだけ更新する、docs/decisions/0012)。
        /// 表示していなかったときは、同じ値でも出し直す。
        /// </summary>
        /// <param name="state">表示する値。</param>
        public void Show(HudState state)
        {
            if (hasShown && state.Equals(lastShown)) return;
            Apply(state, hasShown ? lastShown : (HudState?)null);
            lastShown = state;
            hasShown = true;
            if (canvas != null) canvas.enabled = true;
        }

        /// <summary>表示を消し、文字も空に戻す (シーンに保存される状態と同じにするため)。部品が未設定でも例外にしない。</summary>
        public void Hide()
        {
            hasShown = false;
            if (canvas != null) canvas.enabled = false;
            SetText(activeText, string.Empty);
            SetText(turnText, string.Empty);
            SetText(costText, string.Empty);
            SetText(player1HealthText, string.Empty);
            SetText(player2HealthText, string.Empty);
        }

        /// <summary>
        /// 文字を直す。前回の値があれば、変わった項目だけを直す (文字列の組み立てと TextMeshPro の再描画を、変わらない項目では行わない)。
        /// </summary>
        /// <param name="state">表示する値。</param>
        /// <param name="previous">前回の値。なければ null で、全項目を直す。</param>
        private void Apply(HudState state, HudState? previous)
        {
            if (previous == null || previous.Value.ActivePlayer != state.ActivePlayer || previous.Value.FirstPlayer != state.FirstPlayer)
            {
                SetText(activeText, state.ActiveText());
            }
            if (previous == null || previous.Value.Turn != state.Turn || previous.Value.TurnLimit != state.TurnLimit)
            {
                SetText(turnText, state.TurnText());
            }
            if (previous == null || previous.Value.Cost != state.Cost)
            {
                SetText(costText, state.CostText());
            }
            if (previous == null || previous.Value.Player1Health != state.Player1Health || previous.Value.Player1MaxHealth != state.Player1MaxHealth)
            {
                SetText(player1HealthText, state.HealthText(Core.Pieces.PlayerSide.Player1));
            }
            if (previous == null || previous.Value.Player2Health != state.Player2Health || previous.Value.Player2MaxHealth != state.Player2MaxHealth)
            {
                SetText(player2HealthText, state.HealthText(Core.Pieces.PlayerSide.Player2));
            }
        }

        /// <summary>文字を設定する。部品が未設定なら何もしない。</summary>
        /// <param name="target">文字の部品。</param>
        /// <param name="value">設定する文字列。</param>
        private static void SetText(TMP_Text target, string value)
        {
            if (target != null) target.text = value;
        }
    }
}
