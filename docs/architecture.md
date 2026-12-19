# アーキテクチャ

## 層の分け方

ゲームのルールと、Unity 上の見た目・入力を分ける。ルールは Unity を起動せずにテストできるようにする。

```
Assets/Scripts/
├── Core/            ルール (Chess.Core.asmdef, noEngineReferences: true)
│   ├── Board/       盤・座標・移動
│   └── ...          カード、デッキ、コスト、ターン進行、勝敗判定など
└── (Presentation/)  Unity 側。盤の表示、入力、演出。Core を参照する (未作成)

Tools/
├── Chess.Tools.slnx
├── Core/            Assets/Scripts/Core/**/*.cs を netstandard2.1 / C# 9 でビルドする csproj
├── Core.Tests/      NUnit のテスト (net9.0)
└── gate.sh          検証ゲート
```

依存の向きは `Presentation → Core` の一方向のみ。Core から Unity 側を参照しない。

## Core のルール

- `UnityEngine` / `UnityEditor` を参照しない。asmdef の `noEngineReferences: true` と、Tools/Core の csproj でのビルドの両方で検出される。
- C# 9 までの構文と、netstandard2.1 の API だけを使う (Unity 6 に合わせている)。
- 乱数 (シャッフル、ドロー) は呼び出し側から注入する。テストで結果を固定できるようにする。
- 状態の変更は、ゲームの操作 (移動する、ドローする、カードを使う、ターンを終える) を表すメソッドを通して行う。Unity 側はその結果を読んで表示するだけにする。
- 仕様が決まっていない値 (盤の広さ、体力、コスト量など) は定数として埋め込まず、設定として外から渡せる形にしておく。値は `docs/design/game-design.md` で決まってから入れる。

## Unity 側のルール

- ルールの判定を Unity 側に書かない。必要なら Core に追加してテストを書く。
- Unity 側の見た目は Unity エディタでしか確認できないため、エージェントは PR 本文に「エディタで確認してほしいこと」を書く。

## 新しいファイルを Assets に追加するとき

Unity は Assets 配下のすべてのファイルとフォルダに `.meta` を必要とする。エージェントが Unity を開かずに追加したファイルには、`.meta` を一緒に作ってコミットする (`/new-core-file` スキルを参照)。GUID は他と重複しない新しいものにする。
