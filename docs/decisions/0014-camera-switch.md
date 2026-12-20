# 0014 視点の切り替えは自前で補間し、切り替えている間だけコルーチンで動かす

- 日付: 2026-12-20
- Issue: #41
- 状態: 決定
- 根拠: docs/decisions/0012 の方針 (ゲームの処理は軽く保つ)

## 問題

普段の斜め見下ろしと、マスを指定するときの真上の視点を、滑らかに切り替える。切り替えの仕組みを選ぶ必要があった。

## 選択肢

### 1-A. 自前で補間し、切り替えている間だけコルーチンで動かす (選択)

- 内容: 2つの視点を位置と向きのデータ (`CameraPose`) で持つ。時間に対する位置と向き (smoothstep のイージング) は、Unity に依存しない `CameraTransition` (Presentation/Layout) で計算する。
  `CameraRig` (カメラに付ける) が、切り替えの間だけコルーチンで計算結果を Transform に反映する。
- よい点: パッケージを足さない。計算は Unity なしでゲートと CI でテストできる。止まっているときは毎フレームの処理がない。
- 気になる点: 切り替えの途中で別の視点へ切り替えたときの扱い (今の位置から新しい先へ向かう) を自分で持つ。

### 1-B. Cinemachine を使う (選ばなかった)

- 内容: 視点ごとに仮想カメラを置き、優先度で切り替える。ブレンドは Cinemachine Brain が行う。
- よい点: ブレンドの種類 (イージング、途中の切り替え) が揃っている。今後カメラの演出を増やしやすい。
- 気になる点: パッケージの追加が要る。Brain が有効な間は毎フレームカメラを更新する。視点が2つだけの今は機能が過剰。

## 決定

1-A を選んだ (ユーザーの決定)。

## 影響

- `Assets/Scripts/Presentation/Layout/Camera`: `CameraViewKind` (斜め・真上)、`CameraPose`、`CameraTransition`、`CameraViewSet` (盤の大きさから視点を決める)。`Tools/Presentation.Layout.Tests` でテストする。
- `Assets/Scripts/Presentation/Board/CameraRig.cs`: 呼び出し側は `SetView(CameraViewKind)` (滑らか) か `SnapTo` (すぐ) を呼ぶ。どの場面で切り替えるかは呼び出し側が決める。
- 値 (真上の高さ、斜めの角度、所要時間) は見た目の調整用で仕様ではない。インスペクターで変えられる。
- シーンへの部品の追加は `Assets/Scripts/Editor/Setup/CameraSwitchSetup.cs`。真上の撮影用シーン `Assets/Scenes/Review/BoardTopDown.unity` も作る (MatchScenePreview の対象)。
