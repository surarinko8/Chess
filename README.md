# 盤上カードゲーム (仮)

## 概要

チェスをモチーフにした、1対1の盤上カードゲーム(デジタル)。
各プレイヤーは駒を1つ選び、その駒のデッキで戦う。駒を動かしながら攻撃カードを使い、カードごとに決められたマスへ攻撃する。

仕様は [docs/design/game-design.md](docs/design/game-design.md) にまとめている。

## 開発環境

| ツール | バージョン | 用途 |
| --- | --- | --- |
| Unity | 6000.3.15f1 (HDRP) | ゲーム本体 |
| .NET SDK | 9 以上 | ルール (Core) のビルドとテスト |
| GitHub CLI | - | Issue と PR の操作 |
| Claude Code | - | 開発エージェント |

## ディレクトリ構成

```
Assets/Scripts/Core/   ゲームのルール。UnityEngine に依存しない
Tools/                 Core を Unity の外でビルド・テストするためのプロジェクトとスクリプト
docs/design/           ゲームの仕様
docs/architecture.md   コードの構成
CLAUDE.md              Claude Code が従う開発ルール
.claude/               Claude Code のスキル、フック、権限設定
.github/               Issue と PR のテンプレート
```

詳しくは [docs/architecture.md](docs/architecture.md) を参照。

## ハーネス駆動開発

Claude Code に、決まった手順 (ハーネス) に沿って開発させる。

```
Issue を起票 → ブランチを切る → テストを書く → 実装 → ゲートを通す → コミット → PR
   /issue-create   /issue-start                       Tools/gate.sh            /pr-open
```

- **仕様**: `docs/design/game-design.md` を正とする。未決定事項はエージェントが勝手に決めず、`needs-decision` の Issue で人間に判断を仰ぐ。決まったら `/design-decision` で反映する。
- **ゲート**: `Tools/gate.sh` で `.meta` の抜けを調べ、Core をビルドしてテストする。Unity を起動しないので数秒〜数十秒で終わる。
- **フック**: 変更があるのにゲートを通していなければ、作業の終わりに自動でゲートを実行する。`main` へのコミット・push と PR のマージは止める。
- **マージ**: PR のマージは人間が行う。

### 使い方

```text
> /issue-create 駒の体力とダメージの仕組みを作りたい
> /issue-start 3
> /pr-open
```

### 初回のセットアップ

```bash
Tools/setup-labels.sh   # GitHub に Issue 用のラベルを作る (済み)
Tools/gate.sh           # ゲートが通ることを確認する
```

## Git の運用

1. 1 Issue = 1 ブランチ = 1 PR。ブランチ名は `<タグ>/<Issue番号>-<内容>` とする。
    - 例: `feature/12-cost-pool`
    - タグは以下の通り
        1. 新規機能追加: **feature**
        2. 仕様変更: **modify**
        3. コード整理: **clean**
        4. バグ修正: **fix**
        5. 致命的なバグ修正: **hotfix**
2. `main` からブランチを切り、PR のベースも `main` にする。
3. コミットメッセージは以下のルールに従う。
    - 1行目に `[<タグ>]<概要>` を書く。2行目を空行にして、3行目以降にコミットの詳細を書く。
    - タグは `add` / `modify` / `clean` / `fix` / `hotfix` (初期設定は `init`)。
4. 企画書などの原本 (`*.docx` など) はリポジトリの直下に置いてよいが、コミットしない。内容は `docs/design/` に転記する。
5. エディタ用のディレクトリ (`.vscode/`, `.vs/`) は追跡しない。
