# 0010 盤面の表示はエディタでもスクリプトが生成し、駒は白と黒のマテリアルで塗り分け、表示の取り決めは別の asmdef に置く

- 日付: 2026-12-20
- Issue: #24
- 状態: 決定 (1-A は 0013 で見直した。ゲームのスクリプトは [ExecuteAlways] にせず、編集中の表示は Editor 専用のプレビューが行う)

## 問題

盤と駒を表示するシーン (#24) を作るにあたり、次の3つを決める必要があった。

- レビューのスクリーンショットはシーンを開いた状態 (Play しない状態) で撮る (docs/architecture.md) ため、Play していないときにも盤面を出す方法。
- 1P と 2P の駒の色分けの方法。駒のモデル (#44 の FBX) は1組しかない。
- 表示の取り決め (盤のマスと Unity の位置・向きの対応。BoardLayout) を置く場所。0009 の座標の取り決めに沿っているかを、ゲートと CI で確かめたい。

## 選択肢

### 1-A. 表示用スクリプトを [ExecuteAlways] にし、エディタでも Core のサンプル盤面から駒を生成する (選択。0013 で見直した)

- 内容: 表示用スクリプト (BoardView) が、有効になったときに Core の盤の駒を生成する。試合の状態がなければサンプルの盤面を使う。生成物は HideFlags でシーンに保存しない。
- よい点: Play 中とエディタで同じコードが同じ表示を作るので、見た目が食い違わない。シーンファイルに駒が入らず、差分が小さい。
- 気になる点: 編集中にも動くので、生成の重複・取り残し (シーンの再読み込み、ドメインリロード、OnValidate からの生成など) に気を付ける必要がある。

### 1-B. エディタのメニューで一度生成してシーンに保存し、Play 時に作り直す (選ばなかった)

- よい点: 編集中にスクリプトが動かないので、エディタでの事故が起きにくい。
- 気になる点: Core の盤や配置を変えるたびにメニューを実行し直す必要があり、忘れると見た目が古いままになる。シーンファイルに駒が入る。

### 2-A. 白と黒のマテリアルを2つ Assets に作り (HDRP/Lit)、持ち主で差し替える (選択)

- よい点: 色や質感をマテリアルのインスペクターで調整できる。仕組みが単純。
- 気になる点: 色ごとにマテリアルのファイルが増える。

### 2-B. 1つのマテリアルを MaterialPropertyBlock で色だけ変える (選ばなかった)

- よい点: マテリアルが1つで済む。
- 気になる点: 色以外 (つや) を変えにくい。HDRP では SRP Batcher が効かなくなる。

### 2-C. Blender で塗り分けた FBX を2組書き出す (選ばなかった)

- 気になる点: モデルが2倍になり、直すたびに両方を書き出し直す必要がある。

### 3-A. Presentation の下に UnityEngine を参照しない別の asmdef を作る (選択)

- 内容: `Assets/Scripts/Presentation/Layout/Chess.Presentation.Layout.asmdef` (noEngineReferences: true、Chess.Core を参照)。Tools に Core と同じ条件 (netstandard2.1 / C# 9 / 警告はエラー / ドキュメント必須) でビルドする csproj とテストを作り、`Tools/Chess.Tools.slnx` に入れる。
- よい点: Core にゲームのルールだけを残せる。ゲートと CI でテストできる。今後の表示の計算 (クリックした位置からマスを求めるなど) も同じ場所に置ける。
- 気になる点: asmdef と Tools のプロジェクトが1組増える。

### 3-B. Core に置く (選ばなかった)

- よい点: 既存の Tools/Core と Core.Tests でそのままテストできる。
- 気になる点: ルールを置く Core に、表示の値 (1マスの大きさ、モデルの向き) が混ざる。

### 3-C. Presentation (Unity 側) に置き、EditMode テストで確かめる (選ばなかった)

- 気になる点: ゲートと CI は Unity を起動しないので、テストが実行されない。

## 決定

1-A、2-A、3-A を選んだ。

## 影響

- 表示は `Assets/Scripts/Presentation/Board/BoardView.cs`。Play 中に試合の盤を表示するときは `BoardView.Show(GameBoard)` に渡す。
- (0013 の 3-A で見直し) BoardView は [ExecuteAlways] ではなくなり、駒は差分だけ直す。編集中の生成物の後片付けは、Editor 専用のプレビュー (`Assets/Scripts/Editor/Preview/MatchScenePreview.cs`) が次の約束で行う。
  - シーンを開いたとき・保存の後・Play を終えて編集に戻ったとき・スクリプトの再読み込みの後に作る。作る前に前のプレビューを消すので重ならない。
  - 生成物には保存しない印 (HideFlags.DontSaveInEditor | DontSaveInBuild | NotEditable) を付ける。HideFlags.DontSave は使わない (シーンを閉じても残るため)。
  - シーンの保存の前 (sceneSaving)・Play に入る前 (ExitingEditMode)・スクリプトの再読み込みの前 (beforeAssemblyReload) に消す。シーンに保存される部品 (メッセージの Canvas) は非表示に戻す。
  - 一覧が失われたとき (異常終了など) のため、BoardView と SquareHighlightView の子に保存しない印の付いたものが残っていれば、作る前に消す。
- 駒の色は `Assets/Materials/Pieces/PieceWhite.mat` (1P) と `PieceBlack.mat` (2P)。BoardView のインスペクターで差し替えられる。
- サンプルの盤面 (`SampleBoard`) は見た目の確認用で、仕様ではない。
- 表示の取り決めのうち Unity の型を使わずに計算できるものは `Assets/Scripts/Presentation/Layout` に置き、`Tools/Presentation.Layout.Tests` でテストする。依存の向きは Presentation → Presentation.Layout → Core。
- 駒の向き: 1P は行 0 の側 (-Z) に置き、前方は行が増える向き (+Z)。2P はその逆 (`BoardLayout.GetFacingYaw`)。
  - 同じ取り決めを Core に入れる #39 (`PlayerSideExtensions.GetForward`: 1P は Direction.Up、2P は Down、`GetHomeRow`: 1P は 0、2P は高さ - 1) がマージされ、GetFacingYaw は GetForward の向きから角度を出す形に合わせた (#53)。
- 書き出した駒の FBX は正面 (ナイトの顔) が -Z を向いている。モデルの向きは `BoardLayout.PieceModelFrontYaw` で補正する。
