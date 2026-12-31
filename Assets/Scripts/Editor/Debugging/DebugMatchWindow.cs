using System;
using System.Collections.Generic;
using Chess.Core.Cards;
using Chess.Core.Matches;
using Chess.Core.Pieces;
using Chess.Presentation.Layout;
using Chess.Presentation.Match;
using UnityEditor;
using UnityEngine;

namespace Chess.Editor.Debugging
{
    /// <summary>
    /// デバッグのウィンドウ (メニュー「Chess/デバッグ」、#146、docs/decisions/0039)
    /// 試合の始めの手札と山札の上の並びを指定して保存し (<see cref="DebugMatchSettings"/>)、Play 中は試合の途中で
    /// 手札にカードを足す・残りのコストと駒の体力を書き換える・初期配置からやり直すことができる
    /// <para>
    /// Editor の asmdef にあるので、ゲームの画面とビルドには入らない 書き換えは Core のデバッグの窓口 (<see cref="MatchDebug"/>) を通し、
    /// 表示の更新は試合の持ち主の口 (<see cref="MatchSession.DebugRefresh"/>) に任せる
    /// </para>
    /// <para>
    /// 毎フレームの再描画はしない ウィンドウの操作のほか、マウスがウィンドウに入ったときと Play の切り替えのときだけ描き直す
    /// (試合の値はゲームの操作でも変わるので、ウィンドウを見に来たときに今の値を読み直す)
    /// </para>
    /// </summary>
    internal sealed class DebugMatchWindow : EditorWindow
    {
        /// <summary>選べるカードの ID (デッキタイプの順、その中は ID の順) 最初に描くときに 1 回だけ作る</summary>
        private static string[] cardIds;

        /// <summary>選べるカードの表示 (<see cref="cardIds"/> と同じ順) 「デッキタイプ/名前 (種類・コスト)」で、選ぶときにデッキタイプごとにまとまる</summary>
        private static GUIContent[] cardLabels;

        /// <summary>
        /// 設定の並びの最後に足すカードとして選んでいる位置 (<see cref="cardIds"/> の添え字) 1P の手札・1P の山札の上・2P の手札・2P の山札の上の順
        /// </summary>
        private readonly int[] settingAddSelection = new int[4];

        /// <summary>試合中に手札に足すカードとして選んでいる位置 1P、2P の順</summary>
        private readonly int[] matchAddSelection = new int[2];

        /// <summary>ウィンドウの中身のスクロールの位置</summary>
        private Vector2 scroll;

        /// <summary>見出しの書式 最初に描くときに作る (EditorStyles は描画の外で読むと作られていないことがあるため)</summary>
        private GUIStyle headerStyle;

        /// <summary>ウィンドウを開く</summary>
        [MenuItem("Chess/デバッグ")]
        private static void Open()
        {
            GetWindow<DebugMatchWindow>("デバッグ");
        }

        /// <summary>開いたときに、マウスが入ったときの知らせを受けるようにし、Play の切り替えを見張る</summary>
        private void OnEnable()
        {
            wantsMouseEnterLeaveWindow = true;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        /// <summary>閉じたときに、Play の切り替えの見張りをやめる</summary>
        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }

        /// <summary>Play の切り替えで、試合の操作の出し方が変わるので描き直す</summary>
        /// <param name="change">Play の状態の変化</param>
        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            Repaint();
        }

        /// <summary>ウィンドウを描く</summary>
        private void OnGUI()
        {
            // マウスがウィンドウに入ったら、ゲームの操作で変わった試合の値を読み直すために描き直す (毎フレームは描かない)
            if (Event.current.type == EventType.MouseEnterWindow)
            {
                Repaint();
                return;
            }
            EnsureCardChoices();
            if (headerStyle == null) headerStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13 };

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawOpeningSettings();
            EditorGUILayout.Space(12);
            DrawMatchOperations();
            EditorGUILayout.EndScrollView();
        }

        /// <summary>試合の始めの手札と山札の上の並びの設定を描く Play 中でも変えられ、次に試合を作るとき (やり直しを含む) から使う</summary>
        private void DrawOpeningSettings()
        {
            DebugMatchSettings settings = DebugMatchSettings.instance;
            EditorGUILayout.LabelField("試合の始めの設定", headerStyle);
            EditorGUILayout.HelpBox(
                "初期手札: 指定したカードを先に入れ、通常の枚数 (先攻 3 枚・後攻 4 枚) に足りない分を山札から引きます。\n" +
                "山札の上: シャッフルの直後の山札の上に、上から順に置きます。初期手札の足りない分も、ここから先に引きます。\n" +
                "指定したカードは仮の山札の外から足します。何も指定しなければ通常どおりです。\n" +
                "設定は保存され、次の Play でも使います (試合を作るとき・やり直すときに読みます)。",
                MessageType.None);
            DrawSettingsFor(settings, PlayerSide.Player1);
            DrawSettingsFor(settings, PlayerSide.Player2);
            using (new EditorGUI.DisabledScope(settings.IsEmpty))
            {
                if (GUILayout.Button("指定をすべて消す")) settings.ClearAll();
            }
        }

        /// <summary>1 人分の設定を描く</summary>
        /// <param name="settings">設定</param>
        /// <param name="side">どちらのプレイヤーか</param>
        private void DrawSettingsFor(DebugMatchSettings settings, PlayerSide side)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField(HudState.SideLabel(side), EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                DrawSettingList(settings, side, DebugCardListKind.Hand, $"初期手札 (最大 {DebugMatchSettings.HandCapacity} 枚)");
                DrawSettingList(settings, side, DebugCardListKind.DeckTop, "山札の上 (上から順)");
            }
        }

        /// <summary>設定の並びを 1 つ描く 並びの各カードは選び直しと取り除きができ、最後の行で足せる</summary>
        /// <param name="settings">設定</param>
        /// <param name="side">どちらのプレイヤーか</param>
        /// <param name="kind">手札か山札の上か</param>
        /// <param name="label">見出し</param>
        private void DrawSettingList(DebugMatchSettings settings, PlayerSide side, DebugCardListKind kind, string label)
        {
            EditorGUILayout.LabelField(label);
            IReadOnlyList<string> ids = settings.Get(side, kind);
            using (new EditorGUI.IndentLevelScope())
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        int current = Array.IndexOf(cardIds, ids[i]);
                        if (current < 0)
                        {
                            // カタログにない ID は選び直せないので、そのまま見せて取り除けるようにする (試合では飛ばされる)
                            EditorGUILayout.LabelField($"{i + 1}. (カタログにない: {ids[i]})");
                        }
                        else
                        {
                            int chosen = EditorGUILayout.Popup(new GUIContent($"{i + 1}."), current, cardLabels);
                            if (chosen != current) settings.Set(side, kind, i, cardIds[chosen]);
                        }
                        if (GUILayout.Button("×", GUILayout.Width(24)))
                        {
                            settings.RemoveAt(side, kind, i);
                            // 並びが変わったので、この回の描画はここで止めて次の描画で描き直す
                            GUIUtility.ExitGUI();
                        }
                    }
                }
                bool full = kind == DebugCardListKind.Hand && ids.Count >= DebugMatchSettings.HandCapacity;
                using (new EditorGUI.DisabledScope(full))
                using (new EditorGUILayout.HorizontalScope())
                {
                    int slot = (side == PlayerSide.Player1 ? 0 : 2) + (kind == DebugCardListKind.Hand ? 0 : 1);
                    settingAddSelection[slot] = EditorGUILayout.Popup(new GUIContent("足す"), settingAddSelection[slot], cardLabels);
                    if (GUILayout.Button("追加", GUILayout.Width(48))) settings.Add(side, kind, cardIds[settingAddSelection[slot]]);
                }
            }
        }

        /// <summary>試合の途中の操作を描く Play 中で、盤のシーンの試合があるときだけ出す</summary>
        private void DrawMatchOperations()
        {
            EditorGUILayout.LabelField("試合の途中の操作", headerStyle);
            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Play 中に、試合を変える操作がここに出ます。", MessageType.Info);
                return;
            }
            MatchSession session = MatchSession.DebugActive;
            if (session == null)
            {
                EditorGUILayout.HelpBox("盤のシーン (Board) を Play すると操作できます。", MessageType.Info);
                return;
            }
            using (new EditorGUI.DisabledScope(!session.DebugCanRestart))
            {
                if (GUILayout.Button("初期配置からやり直す (駒はそのまま)", GUILayout.Height(24))) session.DebugRestart();
            }
            Match<Card> match = session.DebugMatch;
            if (match == null)
            {
                EditorGUILayout.HelpBox("初期配置の間です。配置を終えると、手札・コスト・体力を変えられます。", MessageType.Info);
                return;
            }
            string active = HudState.SideLabel(match.ActivePlayer);
            EditorGUILayout.LabelField($"ターン {match.TurnNumber} / {match.TurnLimit}    手番: {active}");
            if (match.IsOver)
            {
                EditorGUILayout.HelpBox("試合は終わりました。やり直すと、また変えられます。", MessageType.Info);
            }
            using (new EditorGUI.DisabledScope(match.IsOver))
            {
                DrawPlayerOperations(session, match, PlayerSide.Player1);
                DrawPlayerOperations(session, match, PlayerSide.Player2);
            }
        }

        /// <summary>1 人分の、試合の途中の操作 (体力・残りのコスト・手札) を描く</summary>
        /// <param name="session">試合の持ち主</param>
        /// <param name="match">試合</param>
        /// <param name="side">どちらのプレイヤーか</param>
        private void DrawPlayerOperations(MatchSession session, Match<Card> match, PlayerSide side)
        {
            PlayerState<Card> player = match.GetPlayer(side);
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField($"{HudState.SideLabel(side)} ({PieceCatalog.Get(player.Piece.Kind).Name})", EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                // 入力の途中の値 (「20」を打つ途中の「2」や、消した途中の空) で書き換えないよう、確定 (Enter かフォーカスを外す) したときだけ反映する
                int maxHealth = player.Piece.Health.Max;
                int health = EditorGUILayout.DelayedIntField($"体力 (0〜{maxHealth})", player.Piece.Health.Current);
                if (health != player.Piece.Health.Current)
                {
                    MatchDebug.TrySetHealth(match, side, Mathf.Clamp(health, 0, maxHealth));
                    session.DebugRefresh();
                }
                int cost = EditorGUILayout.DelayedIntField("残りのコスト", player.RemainingCost);
                if (cost != player.RemainingCost)
                {
                    MatchDebug.TrySetRemainingCost(match, side, Mathf.Max(0, cost));
                    session.DebugRefresh();
                }

                EditorGUILayout.LabelField($"手札 ({player.HandCount} / {player.HandLimit})    山札 {player.DeckCount}    捨て札 {player.DiscardCount}");
                using (new EditorGUI.IndentLevelScope())
                {
                    for (int i = 0; i < player.Hand.Count; i++)
                    {
                        Card card = player.Hand[i];
                        EditorGUILayout.LabelField($"{i + 1}. {card.Name} ({CardFace.KindLabel(card.Kind)}・コスト {card.Cost})");
                    }
                }
                bool full = player.HandCount >= player.HandLimit;
                using (new EditorGUI.DisabledScope(full))
                using (new EditorGUILayout.HorizontalScope())
                {
                    int slot = side == PlayerSide.Player1 ? 0 : 1;
                    matchAddSelection[slot] = EditorGUILayout.Popup(new GUIContent("足すカード"), matchAddSelection[slot], cardLabels);
                    if (GUILayout.Button("手札に足す", GUILayout.Width(80)))
                    {
                        MatchDebug.TryAddCardToHand(match, side, CardCatalog.Get(cardIds[matchAddSelection[slot]]));
                        session.DebugRefresh();
                    }
                }
            }
        }

        /// <summary>
        /// 選べるカードの一覧を、まだなければ作る カタログ (<see cref="CardCatalog"/>) は実行中に変わらないので、1 回だけ作って使い回す
        /// 並びはデッキタイプの順 (駒の順、共通は最後)、その中は ID の順 (仮の山札 <see cref="TrialDeck"/> と同じく、辞書の順に頼らない)
        /// </summary>
        private static void EnsureCardChoices()
        {
            if (cardIds != null) return;
            var ids = new List<string>(CardCatalog.Ids);
            ids.Sort((a, b) =>
            {
                int byType = CardCatalog.Get(a).DeckType.CompareTo(CardCatalog.Get(b).DeckType);
                return byType != 0 ? byType : string.CompareOrdinal(a, b);
            });
            cardIds = ids.ToArray();
            cardLabels = new GUIContent[cardIds.Length];
            for (int i = 0; i < cardIds.Length; i++)
            {
                Card card = CardCatalog.Get(cardIds[i]);
                // 「/」で区切ると、選ぶときのメニューがデッキタイプごとのまとまりになる
                cardLabels[i] = new GUIContent($"{DeckTypeLabel(card.DeckType)}/{card.Name} ({CardFace.KindLabel(card.Kind)}・コスト {card.Cost})");
            }
        }

        /// <summary>デッキタイプの表示名 (駒の名前か「共通」)</summary>
        /// <param name="deckType">デッキタイプ</param>
        /// <returns>表示名</returns>
        private static string DeckTypeLabel(DeckType deckType)
        {
            switch (deckType)
            {
                case DeckType.Pawn: return PieceCatalog.Get(PieceKind.Pawn).Name;
                case DeckType.Knight: return PieceCatalog.Get(PieceKind.Knight).Name;
                case DeckType.Bishop: return PieceCatalog.Get(PieceKind.Bishop).Name;
                case DeckType.Rook: return PieceCatalog.Get(PieceKind.Rook).Name;
                case DeckType.Queen: return PieceCatalog.Get(PieceKind.Queen).Name;
                case DeckType.King: return PieceCatalog.Get(PieceKind.King).Name;
                default: return "共通";
            }
        }
    }
}
