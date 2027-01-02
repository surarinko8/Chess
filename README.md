# 盤上カードゲーム (仮)

チェスの駒を1つ選び、その駒のデッキで戦う 1対1 の盤上カードゲーム (Unity 6 / HDRP)。開発中。

![対戦の画面 (手札から攻撃カードを選び、攻撃の範囲が盤に出ている)](docs/images/board-hand.png)

## どんなゲームか

- 2人はそれぞれ、ポーン・ナイト・ビショップ・ルーク・クイーン・キングから駒を1つ選ぶ。駒ごとに動き方とデッキが違う
- 手番では、共通のコストを使って、駒を動かす・カードを引く・カードを使う
- カードには攻撃・回復・移動補助・特殊の4種類がある。攻撃カードは、カードごとに決まった形のマスを攻撃する
- 相手の駒の体力を 0 にすれば勝ち。15 ターンで決着がつかなければ、相手の駒の体力をより低くまで削った方が勝つ

仕様は [docs/design/game-design.md](docs/design/game-design.md) にまとめている。

![駒を選ぶ画面](docs/images/piece-select.png)

## 役割分担

このゲームは、AI エージェント (Claude Code) に実装させて作っている。

- **自分**: 企画、ゲームの仕様、実装方法と見た目の判断、レビューとマージ。AI エージェントに開発させる仕組み (下の「開発の仕組み」) の設計
- **AI エージェント**: 実装、テスト、実装とは別の役によるレビュー、Issue と PR の作成

仕様にないことや、作り方に複数の案があることは、AI エージェントが勝手に決めず、案を並べて自分が選ぶ。選んだ理由は決定記録 ([docs/decisions](docs/decisions/README.md)) に残している。

## 今できること

- 駒の選択、初期配置、駒の移動 (駒ごとの動き方とコスト)
- 手札の表示と、カードを選んで使う・ドラッグで使う操作
- 攻撃・回復・続く効果・罠などのカード (仕様にある 75 枚のうち 59 枚)
- 体力と勝敗、結果の画面、もう一度・駒の選び直し

これから: 残りのカード、移動補助カードの画面、デバッグの道具、CPU 対戦とオンライン対戦、決まった見た目 ([決定 0040](docs/decisions/README.md)) を画面に入れること。

## 見どころ

- **ルールと Unity の分離**: ゲームのルール (Core) は UnityEngine を参照しない。Unity を起動せずに .NET でビルドとテストができる ([docs/architecture.md](docs/architecture.md))
- **テストと CI**: ルールと表示の計算のテストが約 1,000 件。PR ごとに GitHub Actions でゲート (`Tools/gate.sh`) を実行する。警告はエラー扱いで、公開するメンバーの説明のコメントが抜けていても失敗する
- **決定記録**: 実装方法や見た目の判断を、選ばなかった案とともに 30 件以上残している ([docs/decisions](docs/decisions/README.md))
- **開発の仕組み**: Issue ごとに大きさを見積もり、大きさに合わせた AI のモデルで実装させ、別の AI にレビューさせてから PR を出す。マージは自分が行う。エージェントが従うルールは [AGENTS.md](AGENTS.md)、仕組みの説明は [docs/development.md](docs/development.md)

## 技術の構成

- Unity 6000.3 (HDRP)、C#
- ルールのテスト: .NET 9、NUnit
- CI: GitHub Actions
- 開発: Claude Code (Codex でも同じルールで動く)

## 動かし方

- Unity 6000.3.15f1 でプロジェクトを開き、`Assets/Scenes/PieceSelect.unity` を開いて再生する。今は同じ端末で 1P と 2P を交互に操作する
- テストは、.NET SDK 9 以上、Git Bash、Node.js を入れて `Tools/gate.sh` を実行する

## ディレクトリ構成

```
Assets/Scripts/Core/          ゲームのルール。UnityEngine に依存しない
Assets/Scripts/Presentation/  画面と入力 (Layout は Unity に依存しない表示の計算)
Assets/Scripts/Editor/        エディタ拡張 (撮影、プレビュー)
Tools/                        テスト、ゲート、撮影、Issue とボードの操作のスクリプト
docs/design/                  ゲームの仕様
docs/decisions/               決定記録
docs/architecture.md          コードの構成
docs/development.md           開発の進め方 (AI エージェントに開発させる仕組み)
AGENTS.md                     エージェントが従う開発のルール
```

## 素材

- 駒と盤の 3D モデル: Claude で作成
- フォント: Noto Sans JP (SIL Open Font License、[Assets/Fonts/OFL.txt](Assets/Fonts/OFL.txt))、Liberation Sans (TextMesh Pro 付属)
