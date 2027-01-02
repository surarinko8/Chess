# アーキテクチャ

## 層の分け方

ゲームのルールと、Unity 上の見た目・入力を分ける。ルールは Unity を起動せずにテストできるようにする。

```
Assets/Scripts/
├── Core/            ルール (Chess.Core.asmdef, noEngineReferences: true)
│   ├── Board/       盤・座標・移動 (空いたマスへ動かすことと、入れ替え)
│   ├── Moves/       駒の種類ごとの移動の規則 (行き先とコスト。IMoveRule を種類ごとのクラスが実装する, docs/decisions/0021)
│   ├── Timings/     カードの効果が働くタイミング (EffectTiming の 13 個) と、欄を読んで効果を働かせる処理 (TimingRule を継承し、試合ごとに固定の一覧に並べる, docs/decisions/0025)
│   ├── Placements/  盤のマスに置くもの (罠。建造物は #138) の置き場と決まり。置き場は Core の中だけに持ち、見る人に見えるものだけを Match.GetPlacedObjects で返す (docs/decisions/0033)
│   └── ...          カード、デッキ、コスト、ターン進行、勝敗判定など
├── Editor/          エディタ拡張 (Chess.Editor.asmdef, Editor のみ)
│   ├── Debugging/   デバッグのウィンドウ (メニュー「Chess/デバッグ」。初期手札・山札の上の指定と、試合中の書き換え・やり直し, docs/decisions/0039)
│   ├── Preview/     Play していないときのサンプルの表示 (MatchScenePreview。撮影用, docs/decisions/0013)
│   └── Review/      レビュー用スクリーンショットの撮影 (Tools/capture.sh から使う)
└── Presentation/    Unity 側。盤の表示、入力、演出。Core を参照する (Chess.Presentation.asmdef)
    ├── Board/       盤と駒の表示 (BoardView。差分だけ直す, docs/decisions/0013)、クリックの入力 (BoardInput)、移動先の強調表示 (SquareHighlightView。板を使い回す)、視点の切り替え (CameraRig。切り替え中だけコルーチン, docs/decisions/0014)
    ├── Match/       試合 (Core の Match) を持ち、選ばれたマスを操作の状態に渡して結果を表示に反映する橋渡し (MatchSession, docs/decisions/0011, 0019)。エディタのデバッグのウィンドウから呼ぶ口は MatchSession.Debug.cs に分け、UNITY_EDITOR の中だけに置く (docs/decisions/0039)
    ├── Ui/          画面のメッセージ (MessageView。Prefab に置いた Screen Space - Camera の Canvas と TextMeshPro の表示を切り替える)、手札 (HandView・HandCardView。カードは手札の上限の枚数だけ作って使い回す, docs/decisions/0031)、使う前の確認 (ConfirmDialogView)
    └── Layout/      表示の取り決めのうち Unity に依存しない計算 (BoardLayout、駒の差分 PiecePlacementTracker、視点の補間 CameraTransition) と、マス選択の操作の状態 (MoveController、初期配置の PlacementController など)、手札の並べ方と操作の状態 (Hand/ の HandLayout・CardUseController・仮の山札 TrialDeck) (Chess.Presentation.Layout.asmdef, noEngineReferences: true)

Tools/
├── Chess.Tools.slnx
├── Core/            Assets/Scripts/Core/**/*.cs を netstandard2.1 / C# 9 でビルドする csproj
├── Core.Tests/      NUnit のテスト (net9.0)
├── Presentation.Layout/        Assets/Scripts/Presentation/Layout/**/*.cs を Core と同じ条件でビルドする csproj
├── Presentation.Layout.Tests/  その NUnit のテスト (net9.0)
├── gate.sh          検証ゲート (CI でも同じものを実行する)
├── ensure-meta.sh   .meta の作成・検査
├── capture.sh       シーンのスクリーンショット撮影
├── publish-shots.sh スクリーンショットを review-assets ブランチに上げて PR 用の Markdown を出す
├── review-checkout.sh  ユーザーのレビュー用の作業フォルダ (../worktrees/review) に、main の最新に PR をマージした状態か main を取り出す
├── board.sh         Issue のボード (GitHub Projects) の状態を変える
├── issue-check.sh   Issue の受け入れ条件にチェックを付ける
└── setup-*.sh       ラベルとボードの初期設定
```

依存の向きは `Presentation → Presentation.Layout → Core` の一方向のみ (Presentation は Core も直接参照する)。Core から Unity 側を参照しない。

## Core のルール

- `UnityEngine` / `UnityEditor` を参照しない。asmdef の `noEngineReferences: true` と、Tools/Core の csproj でのビルドの両方で検出される。
- C# 9 までの構文と、netstandard2.1 の API だけを使う (Unity 6 に合わせている)。
- 乱数 (シャッフル、ドロー) は呼び出し側から注入する。テストで結果を固定できるようにする。
- 状態の変更は、ゲームの操作 (移動する、ドローする、カードを使う、ターンを終える) を表すメソッドを通して行う。Unity 側はその結果を読んで表示するだけにする。
- 仕様が決まっていない値 (盤の広さ、体力、コスト量など) は定数として埋め込まず、設定として外から渡せる形にしておく。値は `docs/design/game-design.md` で決まってから入れる。

## Unity 側のルール

- ルールの判定を Unity 側に書かない。必要なら Core に追加してテストを書く。
- 表示の部品は試合の始めに作って使い回し、操作のたびに生成・破棄しない。盤が変わったら差分だけ直し、表示していないあいだは毎フレームの処理 (Update) をしない (docs/decisions/0013)。
- 見た目は `Tools/capture.sh` のスクリーンショットでレビューする。撮影はシーンのカメラを RenderTexture に描画して行うので、次を守る。
  - レビューしたい画面は、シーンを開いた状態 (Play しない状態) で見た目がわかるようにする。Play 中にしか出ない表示は、エディタ上でも確認できる仕組みを用意する。
    その仕組みは Editor 専用のプレビュー (`Assets/Scripts/Editor/Preview`) に書き、ゲームのスクリプトを `[ExecuteAlways]` にしない (docs/decisions/0013)。
  - UI の Canvas は Screen Space - Camera にする。Screen Space - Overlay はカメラの描画に含まれず、写らない。
  - 撮影に使うカメラは MainCamera タグを付けるか、`Tools/capture.sh -c <名前>` で指定する。
- 撮影するシーンの一覧は `Tools/review-scenes.txt`。
- 表示の取り決めのうち Unity の型を使わずに計算できるもの (盤のマスと位置・向きの対応 `BoardLayout` など。docs/decisions/0009) は `Presentation/Layout` に置き、`Tools/Presentation.Layout.Tests` でテストする (docs/decisions/0010)。
  - Core にはゲームのルールだけを置き、表示の値を混ぜない。
  - `Presentation/Layout` も Core と同じく `UnityEngine` を参照せず、C# 9 と netstandard2.1 の範囲で書く (asmdef の `noEngineReferences: true` と Tools の csproj で検出される)。
  - Unity 側で位置を計算し直さない。

## 新しいファイルを Assets に追加するとき

Unity は Assets 配下のすべてのファイルとフォルダに `.meta` を必要とする。エージェントが Unity を開かずに追加したファイルには、`.meta` を一緒に作ってコミットする。`Tools/ensure-meta.sh` を実行すると、抜けている `.meta` を新しい GUID で作る。
