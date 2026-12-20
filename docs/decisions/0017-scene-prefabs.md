# 0017 シーンの部品は Prefab にまとめ、正は Prefab とシーンにする

- 日付: 2026-12-21
- Issue: #65
- 状態: 決定

## 問題

シーンの部品を Editor の Setup スクリプト (AddComponent などでシーンを組み立てるもの) で作っていた。
スクリプトとシーンのどちらが正か分かりにくく、何がどこにあるかはスクリプトを読まないと分からなかった。
CLAUDE.md の「シーン・アセットは手で書き換えない」との関係も整理が必要だった。

## 選択肢

- A: Setup スクリプトを正にして、実行のたびにシーンを組み立てる (従来)
- B: 部品のまとまりを Prefab にし、シーンには Prefab を置くだけにする。正は Prefab とシーン

## 決定

B を選んだ (ユーザーの決定)。

- 正は Prefab とシーン。スクリプトからシーンを組み立て直さない。
- エージェントは .unity / .prefab を手で書き換えない。Prefab の作成・修正は、Editor スクリプト (PrefabUtility.SaveAsPrefabAsset など) を
  Unity の batchmode (-executeMethod) で1回実行して行う。スクリプトは使い捨てで、コミットしない。
  シーンへの配置も同じ (Prefab を置き、シーンでしか持てない参照だけを設定する)。
- 部品の分け方 (Assets/Prefabs):
  - Board/BoardView.prefab: BoardView、入力の当たり判定 (BoardInput、BoxCollider)、強調表示 (Highlight)。強調表示の板は Board/SquareHighlight.prefab
  - Camera/MainCamera.prefab: カメラ、CameraRig (視点の切り替え)、PhysicsRaycaster、HDRP のカメラ設定
  - Ui/MessageUi.prefab: メッセージの Canvas (Screen Space - Camera)、帯、文字
  - System/EventSystem.prefab: EventSystem と入力モジュール (入力の割り当ては Assets/InputSystem_Actions.inputactions の UI を参照)
- シーンが持つもの: 環境 (Sun、Volume など)、試合の持ち主 (Match、MatchSession)、MatchSession から Prefab 内の部品への参照、MessageUi の worldCamera (カメラへの参照)。
  別のシーンから Prefab 内の部品を指す参照は Prefab には保存できないため。
- 撮影用のシーン (Assets/Scenes/Review) は Board.unity と同じ Prefab を置いたシーン。見せる状態はシーンのパスから MatchScenePreview が決める。
- 後の作業 (#54 初期配置の操作など) は、これらの Prefab を置いたシーンに足す。盤の中身を変えるときは BoardView.prefab を直す。

## 影響

- MoveSelectSetup と CameraSwitchSetup は削除した。TextMeshPro の必須リソース・フォント・強調表示のマテリアルは作成済みで、コミットされている。
- 新しいシーンは、Prefab を置いて MatchSession の参照を設定して作る。
- EventSystem の入力の割り当ては、従来のシーンに埋め込んだ既定の割り当て (DefaultInputActions) から、プロジェクトの InputSystem_Actions の UI に変わった。操作の割り当ては同じ。
- 0011、0013、0014 にある Setup スクリプトの記述は、この決定で置き換わる。
