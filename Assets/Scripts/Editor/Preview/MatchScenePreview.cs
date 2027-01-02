using System.Collections.Generic;
using Chess.Core.Board;
using Chess.Core.Cards;
using Chess.Core.Config;
using Chess.Core.Pieces;
using Chess.Presentation.Board;
using Chess.Presentation.Layout;
using Chess.Presentation.Match;
using Chess.Presentation.Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chess.Editor.Preview
{
    /// <summary>
    /// Play していないとき (シーンを開いただけのとき) に、盤のシーンへサンプルの試合の表示を出す。
    /// レビューのスクリーンショット (Tools/capture.sh) はシーンを開いた状態で撮るため、その見た目を作る (docs/architecture.md の「Unity 側のルール」)。
    /// <para>
    /// docs/decisions/0013 により、ゲームのスクリプト (BoardView、SquareHighlightView、MessageView、MatchSession) は [ExecuteAlways] にせず、
    /// 編集中の表示はこの Editor 専用のクラスだけが行う (Editor の asmdef にあるので、ビルドには入らない)。
    /// 表示は、ゲームのスクリプトの公開の操作 (<see cref="MatchSession.StartSession(int)"/>、<see cref="MatchSession.OnSquareSelected"/>) を
    /// 呼んで作るので、Play 中の実際の操作と同じ見た目になる。
    /// </para>
    /// <para>
    /// プレビューで生成したオブジェクトは保存しない印 (HideFlags) を付け、シーンの保存・Play の開始・スクリプトの再読み込みの前に消す。
    /// シーンに保存されている部品 (メッセージと HUD の Canvas) は、保存の前に保存されている状態 (非表示。カメラは斜め見下ろし) に戻し、保存の後に出し直す。
    /// </para>
    /// </summary>
    [InitializeOnLoad]
    internal static class MatchScenePreview
    {
        /// <summary>シーンごとに見せる状態。</summary>
        private enum PreviewState
        {
            /// <summary>何も選んでいない普通の状態 (駒だけ)。</summary>
            None,

            /// <summary>操作するプレイヤーの駒を選んだ移動モード (移動先の板が出る)。</summary>
            MoveMode,

            /// <summary>コストが 0 のときに駒を選んだ状態 (移動モードに入らず、コスト不足のメッセージが出る)</summary>
            InsufficientCost,

            /// <summary>2P が先攻 (クイーン) で駒を選んだ移動モード 近いマスは払え、遠いマスは払えないので、色の見分けとコストの数字を撮影で確かめる (#91)</summary>
            MoveCostMixed,

            /// <summary>初期配置の途中 (1P の駒を置いたあとで、2P の置けるマスの板が出る)。</summary>
            Placement,

            /// <summary>2P が先攻 (白) の、何も選んでいない普通の状態。駒の色が先攻に合うことを撮影で確かめる (#104)。</summary>
            ObliquePlayer2First,

            /// <summary>2P が先攻 (白) の、初期配置の途中。配置の間から駒に色が付くことを撮影で確かめる (#104)。</summary>
            PlacementPlayer2First,

            /// <summary>2P の駒の体力が 0 になって 1P が勝った結果の画面 (#82)。</summary>
            ResultDefeat,

            /// <summary>打ち切りのターン数まで進み、体力の最低値の比べで 1P が勝った結果の画面 (#82)。</summary>
            ResultTurnLimit,

            /// <summary>両方の駒の体力が同時に 0 になって引き分けた結果の画面 (#82)。</summary>
            ResultDraw,

            /// <summary>手番の人の手札を出し、真ん中のカードにマウスを乗せて飛び出させた状態 (#26)</summary>
            HandHover,

            /// <summary>手札の攻撃カードを選び、範囲を盤上に出して「使用する」ボタンを出した状態 (#26)</summary>
            HandAttackRange,

            /// <summary>満タンの駒への回復カードを選んで「使用する」を押し、確認を出した状態 (#26)</summary>
            HandHealConfirm,

            /// <summary>手札の移動補助カードを選んで使用し、行き先を選ぶ段階 (候補のマスが光り、真上の視点) にした状態 (#130)</summary>
            HandMoveCandidates,

            /// <summary>千鳥足の行軍の 1 回目を動かし、2 回目の候補のマスと「ここで止める」を出した状態 (#130)</summary>
            HandFollowUp
        }

        /// <summary>
        /// プレビューで生成したオブジェクトに付ける HideFlags。シーンにもビルドにも保存せず、インスペクターでも編集させない。
        /// HideFlags.DontSave は使わない。DontUnloadUnusedAsset が含まれ、シーンを閉じても残る (取り残される) ため (docs/decisions/0010)。
        /// </summary>
        private const HideFlags PreviewFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild | HideFlags.NotEditable;

        /// <summary>
        /// シーンのパスごとの、見せる状態。ここにないシーンは <see cref="PreviewState.None"/>。
        /// 撮影用のシーン (Assets/Scenes/Review) は、Board.unity と同じく Prefab を置いたシーン (docs/decisions/0017)。シーンを足したらここにも足す。
        /// </summary>
        private static readonly Dictionary<string, PreviewState> StatesByScene = new Dictionary<string, PreviewState>
        {
            { "Assets/Scenes/Board.unity", PreviewState.MoveMode },
            { "Assets/Scenes/Review/BoardInsufficientCost.unity", PreviewState.InsufficientCost },
            { "Assets/Scenes/Review/BoardMoveCostMixed.unity", PreviewState.MoveCostMixed },
            { "Assets/Scenes/Review/BoardOblique.unity", PreviewState.None },
            { "Assets/Scenes/Review/BoardPlacement.unity", PreviewState.Placement },
            { "Assets/Scenes/Review/BoardObliquePlayer2First.unity", PreviewState.ObliquePlayer2First },
            { "Assets/Scenes/Review/BoardPlacementPlayer2First.unity", PreviewState.PlacementPlayer2First },
            { "Assets/Scenes/Review/BoardResultDefeat.unity", PreviewState.ResultDefeat },
            { "Assets/Scenes/Review/BoardResultTurnLimit.unity", PreviewState.ResultTurnLimit },
            { "Assets/Scenes/Review/BoardResultDraw.unity", PreviewState.ResultDraw },
            { "Assets/Scenes/Review/BoardHandHover.unity", PreviewState.HandHover },
            { "Assets/Scenes/Review/BoardHandAttackRange.unity", PreviewState.HandAttackRange },
            { "Assets/Scenes/Review/BoardHandHealConfirm.unity", PreviewState.HandHealConfirm },
            { "Assets/Scenes/Review/BoardHandMoveCandidates.unity", PreviewState.HandMoveCandidates },
            { "Assets/Scenes/Review/BoardHandFollowUp.unity", PreviewState.HandFollowUp },
        };

        /// <summary>撮影の手札を作るときに試す乱数の種の数 見せたいカードが手札に来る種を、0 から順に探す</summary>
        private const int HandSeedAttempts = 1000;

        /// <summary>駒の選択のシーン (#83) のうち、1P と 2P の駒を選んだ状態を見せるシーンのパス ほかの選択のシーンは何も選んでいない状態</summary>
        private const string PieceSelectChosenScene = "Assets/Scenes/Review/PieceSelectChosen.unity";

        /// <summary>
        /// プレビューで生成したオブジェクト。片付けのときにこれを消す。
        /// スクリプトの再読み込みで空に戻るが、その前に <see cref="ClearAll"/> で消している。
        /// </summary>
        private static readonly List<GameObject> generated = new List<GameObject>();

        /// <summary>
        /// エディタの起動時とスクリプトの再読み込みの後に呼ばれ、シーンの開閉・保存・Play の切り替えを見張り始める。
        /// </summary>
        static MatchScenePreview()
        {
            EditorSceneManager.sceneOpened += (scene, _) => Apply(scene);
            EditorSceneManager.sceneSaving += (scene, _) => Clear(scene);
            EditorSceneManager.sceneSaved += Apply;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += ClearAll;

            // スクリプトの再読み込みの後は、開いているシーンにプレビューがない (再読み込みの前に消した) ので出し直す。
            // 起動の直後はシーンの読み込みが終わっていないことがあるので、エディタの次の更新まで遅らせる
            EditorApplication.delayCall += ApplyAll;
        }

        /// <summary>Play を始める前にプレビューを消し、Play を終えて編集に戻ったら出し直す。</summary>
        /// <param name="change">Play の状態の変化。</param>
        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            // Play 中にプレビューが残ると、試合の表示と重なる。Play に入る前 (シーンが Play 用に複製される前) に消す
            if (change == PlayModeStateChange.ExitingEditMode) ClearAll();
            else if (change == PlayModeStateChange.EnteredEditMode) ApplyAll();
        }

        /// <summary>開いているすべてのシーンにプレビューを出す。</summary>
        private static void ApplyAll()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Apply(SceneManager.GetSceneAt(i));
            }
        }

        /// <summary>開いているすべてのシーンのプレビューを消す。</summary>
        private static void ClearAll()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Clear(SceneManager.GetSceneAt(i));
            }
            generated.Clear();
        }

        /// <summary>
        /// シーンにプレビューを出す。前のプレビューは消してから作るので、何度呼んでも重ならない。
        /// 試合の持ち主 (<see cref="MatchSession"/>) があればサンプルの試合を始めてシーンごとの状態にし、
        /// なければ駒の表示 (<see cref="BoardView"/>) にサンプルの盤面だけを出す。
        /// </summary>
        /// <param name="scene">出すシーン。</param>
        private static void Apply(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Clear(scene);

            // 駒の選択の画面は、選んだ状態を撮影するシーンだけ、実際の操作と同じ経路 (Select) で 1P と 2P の駒を選ぶ
            if (scene.path == PieceSelectChosenScene)
            {
                foreach (PieceSelectView select in FindInScene<PieceSelectView>(scene))
                {
                    select.Select(PlayerSide.Player1, PieceKind.Pawn);
                    select.Select(PlayerSide.Player2, PieceKind.Rook);
                }
            }

            // 生成したものを見分けるため、作る前にシーンにあったオブジェクトを覚えておく
            HashSet<GameObject> before = CollectObjects(scene);

            // 途中で例外が出ても、それまでに生成したものに保存しない印を付けて片付けの一覧に入れる (シーンに保存されて取り残されないため)
            try
            {
                List<MatchSession> sessions = FindInScene<MatchSession>(scene);
                if (sessions.Count > 0)
                {
                    PreviewState state = StatesByScene.TryGetValue(scene.path, out PreviewState found) ? found : PreviewState.None;
                    foreach (MatchSession session in sessions)
                    {
                        if (!session.enabled || !session.gameObject.activeInHierarchy) continue;
                        if (state == PreviewState.HandHover || state == PreviewState.HandAttackRange || state == PreviewState.HandHealConfirm
                            || state == PreviewState.HandMoveCandidates || state == PreviewState.HandFollowUp)
                        {
                            ApplyHand(scene, session, state);
                            continue;
                        }
                        ApplyState(session, state);
                    }
                }
                else
                {
                    foreach (BoardView view in FindInScene<BoardView>(scene))
                    {
                        if (!view.enabled || !view.gameObject.activeInHierarchy) continue;
                        view.Show(SampleBoard.Create(GameConfig.Standard), PlayerSide.Player1);
                    }
                }
            }
            finally
            {
                MarkGenerated(scene, before);
            }
        }

        /// <summary>
        /// サンプルの試合を始め、見せる状態にする。実際の操作 (駒のマスを選ぶ) と同じ経路を通す。
        /// </summary>
        /// <param name="session">試合の持ち主。</param>
        /// <param name="state">見せる状態。</param>
        private static void ApplyState(MatchSession session, PreviewState state)
        {
            // 初期配置は、1P の駒を実際の操作と同じ経路で置いて、2P の置けるマスを出す
            if (state == PreviewState.Placement || state == PreviewState.PlacementPlayer2First)
            {
                session.StartPlacement(session.CostPerTurn, CreateRandomFirst(state == PreviewState.PlacementPlayer2First ? PlayerSide.Player2 : PlayerSide.Player1));
                session.OnSquareSelected(new BoardPosition(session.Board.Width / 2 - 1, 0));
                return;
            }

            // コスト不足は、コストが 0 のターンで駒を選んで作る
            // 先攻は撮影用に固定する。実行時は乱数 (Q-06) だが、撮影が撮るたびに変わらないよう、決まった側が先攻になる乱数を渡す
            // 2P が先攻の状態だけ 2P、それ以外は 1P
            bool player2First = state == PreviewState.ObliquePlayer2First || state == PreviewState.MoveCostMixed;
            System.Random first = CreateRandomFirst(player2First ? PlayerSide.Player2 : PlayerSide.Player1);
            if (state == PreviewState.InsufficientCost) session.StartSession(0, first);
            else session.StartSession(session.CostPerTurn, first);

            if (state == PreviewState.ResultDefeat || state == PreviewState.ResultTurnLimit || state == PreviewState.ResultDraw)
            {
                ApplyResult(session, state);
                return;
            }

            if (state == PreviewState.None) return;
            if (TryFindPieceOf(session.Board, session.ActivePlayer, out BoardPosition position))
            {
                session.OnSquareSelected(position);
            }
        }

        /// <summary>
        /// 結果の画面を作る。カードの効果がまだ画面にないので、Core の体力 (<see cref="Piece.Health"/>) を直接減らし、
        /// 試合の持ち主に反映させる (体力 0 は <see cref="MatchSession.RefreshState"/>、打ち切りは手番を終え続けて進める)。
        /// </summary>
        /// <param name="session">試合の持ち主。サンプルの試合が始まっていること。</param>
        /// <param name="state">結果の状態。</param>
        private static void ApplyResult(MatchSession session, PreviewState state)
        {
            if (!TryFindPieceOf(session.Board, PlayerSide.Player1, out BoardPosition position1)
                || !TryFindPieceOf(session.Board, PlayerSide.Player2, out BoardPosition position2)) return;
            session.Board.TryGetPieceAt(position1, out Piece piece1);
            session.Board.TryGetPieceAt(position2, out Piece piece2);

            if (state == PreviewState.ResultTurnLimit)
            {
                // 最低値は 1P が 15、2P が 12 なので、2P をより低く削った 1P の勝ちになる
                piece1.Health.Damage(piece1.Health.Max - 15);
                piece2.Health.Damage(piece2.Health.Max - 12);
                // 先攻と後攻が各自 TurnLimit 回ずつ手番を終えると打ち切りになる (Q-07)。終わったあとの EndTurn は断られるだけ
                for (int i = 0; i < GameConfig.Standard.DrawTurnLimit * 2; i++) session.EndTurn();
                return;
            }

            piece2.Health.Damage(piece2.Health.Max);
            if (state == PreviewState.ResultDraw) piece1.Health.Damage(piece1.Health.Max);
            session.RefreshState();
        }

        /// <summary>
        /// 手札の状態を作る (#26) 見せたいカードが手番の人の手札に来るまで、乱数の種を 0 から順に変えてサンプルの試合を始め直す
        /// 種は決まった順に試すので、撮るたびに同じ手札になる カードを選ぶ・使うのは実際の操作と同じ経路 (SelectHandCard、RequestCardUse) を通す
        /// </summary>
        /// <param name="scene">シーン 手札の表示を探すのに使う</param>
        /// <param name="session">試合の持ち主</param>
        /// <param name="state">手札の状態</param>
        private static void ApplyHand(Scene scene, MatchSession session, PreviewState state)
        {
            int index = -1;
            // 千鳥足の行軍はポーンのカードなので、見せる状態だけ両方をポーンにする (先攻が 1P でも 2P でも手札に来る)
            PieceKind kind1 = state == PreviewState.HandFollowUp ? PieceKind.Pawn : PieceKind.Knight;
            PieceKind kind2 = state == PreviewState.HandFollowUp ? PieceKind.Pawn : PieceKind.Queen;
            for (int seed = 0; seed < HandSeedAttempts && index < 0; seed++)
            {
                session.StartSession(session.CostPerTurn, new System.Random(seed), kind1, kind2);
                index = FindHandCard(session.ActiveHand, state, session.CostPerTurn);
            }
            if (index < 0)
            {
                Debug.LogWarning($"撮影の手札に見せたいカードが来なかったため、{state} の状態を作れませんでした。");
                return;
            }
            if (state == PreviewState.HandHover)
            {
                foreach (HandView hand in FindInScene<HandView>(scene)) hand.SetHovered(index);
                return;
            }
            session.SelectHandCard(index);
            // 確認と、行き先を選ぶ段階 (候補のマスが光り、真上の視点になる、docs/decisions/0035) は、使用を押して入る
            if (state == PreviewState.HandHealConfirm || state == PreviewState.HandMoveCandidates || state == PreviewState.HandFollowUp) session.RequestCardUse();
            // 千鳥足の行軍は、実際の操作と同じく、光った候補のマスの 1 つを選んで 1 回目を動かす
            if (state == PreviewState.HandFollowUp && session.DestinationPositions.Count > 0)
            {
                session.OnSquareSelected(session.DestinationPositions[0]);
            }
        }

        /// <summary>手札の状態ごとに、見せたいカードの添え字を探す</summary>
        /// <param name="hand">手番の人の手札</param>
        /// <param name="state">手札の状態</param>
        /// <param name="cost">1 ターンのコスト 攻撃カードは使える (暗くない) ものを選ぶ</param>
        /// <returns>添え字 なければ -1</returns>
        private static int FindHandCard(IReadOnlyList<Card> hand, PreviewState state, int cost)
        {
            // 乗せた状態は、カードが重なって見えるよう手札が 3 枚以上のときの真ん中のカード
            if (state == PreviewState.HandHover) return hand.Count >= 3 ? hand.Count / 2 : -1;
            for (int i = 0; i < hand.Count; i++)
            {
                if (state == PreviewState.HandAttackRange && hand[i] is AttackCard && hand[i].Cost <= cost) return i;
                if (state == PreviewState.HandHealConfirm && hand[i] is HealCard) return i;
                // 行き先を選ぶ移動補助カードのうち、コストが足りるもの (暗くない)
                if (state == PreviewState.HandMoveCandidates && hand[i].UsesDestination && hand[i].Cost <= cost) return i;
                if (state == PreviewState.HandFollowUp && ReferenceEquals(hand[i], CardCatalog.Get(CardCatalog.PawnZigzagMarch)) && hand[i].Cost <= cost) return i;
            }
            return -1;
        }

        /// <summary>白黒の割り当てで、指定した側が先攻 (白) になる乱数を作る。最初に Next(2) を 1 回引き、0 なら 1P、1 なら 2P が先攻。</summary>
        /// <param name="first">先攻にしたいプレイヤー。</param>
        /// <returns>最初の Next(2) の結果が <paramref name="first"/> を先攻にする乱数。</returns>
        private static System.Random CreateRandomFirst(PlayerSide first)
        {
            int wanted = first == PlayerSide.Player1 ? 0 : 1;
            for (int seed = 0; ; seed++)
            {
                if (new System.Random(seed).Next(2) == wanted) return new System.Random(seed);
            }
        }

        /// <summary>
        /// シーンのプレビューを消し、保存されている状態に戻す。生成したオブジェクトを消し、メッセージを非表示にする。
        /// </summary>
        /// <param name="scene">消すシーン。</param>
        private static void Clear(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;

            for (int i = generated.Count - 1; i >= 0; i--)
            {
                GameObject obj = generated[i];
                // 親と一緒に既に消えたもの (Unity の null) は外すだけ
                if (obj == null)
                {
                    generated.RemoveAt(i);
                    continue;
                }
                if (obj.scene != scene) continue;
                Object.DestroyImmediate(obj);
                generated.RemoveAt(i);
            }

            // 一覧が失われた (Unity の異常終了などで再読み込みの前の片付けが動かなかった) ときのため、
            // 生成先の表示の子に、保存しない印が付いたものが残っていれば消す
            DestroyMarkedChildren(FindInScene<BoardView>(scene));
            DestroyMarkedChildren(FindInScene<SquareHighlightView>(scene));
            // 手札のカードは手札の表示の子 (帯) の下に作られるので、子孫まで調べる
            foreach (HandView hand in FindInScene<HandView>(scene))
            {
                DestroyMarkedDescendants(hand.transform);
            }

            foreach (MessageView message in FindInScene<MessageView>(scene))
            {
                message.Hide();
            }

            foreach (ResultView result in FindInScene<ResultView>(scene))
            {
                result.Hide();
            }

            // 手札と確認も、保存される状態 (非表示) に戻す
            foreach (HandView hand in FindInScene<HandView>(scene))
            {
                hand.Hide();
            }

            foreach (ConfirmDialogView confirm in FindInScene<ConfirmDialogView>(scene))
            {
                confirm.Hide();
            }

            // 駒の選択も、保存される状態 (何も選んでいない) に戻す
            foreach (PieceSelectView select in FindInScene<PieceSelectView>(scene))
            {
                select.ClearSelection();
            }

            // HUD も同じく、保存される状態 (非表示で文字は空) に戻す
            foreach (HudView hud in FindInScene<HudView>(scene))
            {
                hud.Hide();
            }

            // 移動モードのプレビューで真上に動いたカメラを、保存されている状態 (斜め見下ろし) に戻す
            foreach (CameraRig rig in FindInScene<CameraRig>(scene))
            {
                rig.SnapTo(CameraViewKind.Oblique);
            }
        }

        /// <summary>
        /// プレビューの前になかったオブジェクトに、保存しない印を付け、片付けの一覧に入れる。
        /// 子だけがシーンに保存されて取り残されないよう、生成したものの子すべてに付ける。
        /// </summary>
        /// <param name="scene">調べるシーン。</param>
        /// <param name="before">プレビューの前にあったオブジェクト。</param>
        private static void MarkGenerated(Scene scene, HashSet<GameObject> before)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject obj = t.gameObject;
                    if (before.Contains(obj)) continue;
                    obj.hideFlags |= PreviewFlags;
                    // 一覧には生成したものの一番上だけを入れる (親を消せば子も消える)
                    if (t.parent == null || before.Contains(t.parent.gameObject)) generated.Add(obj);
                }
            }
        }

        /// <summary>表示の子のうち、保存しない印が付いたものを消す。</summary>
        /// <typeparam name="T">表示の型。</typeparam>
        /// <param name="views">表示。</param>
        private static void DestroyMarkedChildren<T>(List<T> views) where T : Component
        {
            foreach (T view in views)
            {
                Transform parent = view.transform;
                // 消すと子の並びが詰まるので、後ろから調べる
                for (int i = parent.childCount - 1; i >= 0; i--)
                {
                    GameObject child = parent.GetChild(i).gameObject;
                    if ((child.hideFlags & HideFlags.DontSaveInEditor) != 0) Object.DestroyImmediate(child);
                }
            }
        }

        /// <summary>子孫のうち、保存しない印が付いたものを消す (印の付いたものの子は親と一緒に消える)</summary>
        /// <param name="parent">調べる親</param>
        private static void DestroyMarkedDescendants(Transform parent)
        {
            // 消すと子の並びが詰まるので、後ろから調べる
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if ((child.gameObject.hideFlags & HideFlags.DontSaveInEditor) != 0) Object.DestroyImmediate(child.gameObject);
                else DestroyMarkedDescendants(child);
            }
        }

        /// <summary>シーンにあるすべてのオブジェクト (非アクティブも含む) を集める。</summary>
        /// <param name="scene">調べるシーン。</param>
        /// <returns>オブジェクトの集合。</returns>
        private static HashSet<GameObject> CollectObjects(Scene scene)
        {
            var result = new HashSet<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    result.Add(t.gameObject);
                }
            }
            return result;
        }

        /// <summary>シーンにあるコンポーネントを集める (非アクティブのものも含む)。複数のシーンを開いているときに、別のシーンのものを含めない。</summary>
        /// <typeparam name="T">コンポーネントの型。</typeparam>
        /// <param name="scene">調べるシーン。</param>
        /// <returns>見つかったコンポーネント。</returns>
        private static List<T> FindInScene<T>(Scene scene) where T : Component
        {
            var result = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                result.AddRange(root.GetComponentsInChildren<T>(true));
            }
            return result;
        }

        /// <summary>盤から、指定のプレイヤーの駒を1つ探す (行の小さい順、同じ行では列の小さい順で最初のもの)。</summary>
        /// <param name="board">盤。null なら見つからない。</param>
        /// <param name="owner">プレイヤー。</param>
        /// <param name="position">見つかった駒のマス。</param>
        /// <returns>見つかったら true。</returns>
        private static bool TryFindPieceOf(GameBoard board, PlayerSide owner, out BoardPosition position)
        {
            position = default;
            if (board == null) return false;
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    var candidate = new BoardPosition(x, y);
                    if (board.TryGetPieceAt(candidate, out Piece piece) && piece.Owner == owner)
                    {
                        position = candidate;
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
