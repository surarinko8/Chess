# 盤上カードゲーム (仮)

## 概要

チェスをモチーフにした、1対1の盤上カードゲーム(デジタル)。
各プレイヤーは駒を1つ選び、その駒のデッキで戦う。駒を動かしながら攻撃カードを使い、カードごとに決められたマスへ攻撃する。

仕様は [docs/design/game-design.md](docs/design/game-design.md) にまとめている。

## 開発環境

- Unity 6000.3.15f1 (HDRP): ゲーム本体
- .NET SDK 9 以上: ルール (Core) のビルドとテスト
- GitHub CLI: Issue、ボード、PR の操作 (`project` スコープが必要)
- Node.js: スクリプト内の JSON 処理
- Claude Code: 開発エージェント

## ディレクトリ構成

```
Assets/Scripts/Core/    ゲームのルール。UnityEngine に依存しない
Assets/Scripts/Editor/  エディタ拡張 (レビュー用スクリーンショットの撮影)
Tools/                  Core のビルド・テスト、ゲート、撮影、ボード操作、マージ待ちと後片付け、レビュー用フォルダへの取り出しのスクリプト
docs/design/            ゲームの仕様
docs/decisions/         実装方法の決定記録
docs/architecture.md    コードの構成
docs/orchestration.md   サブエージェントへの振り分けとサイズの基準
AGENTS.md               エージェント (Claude Code、Codex) が従う開発ルール
CLAUDE.md               Claude Code だけのルール (AGENTS.md を読み込む)
.agents/skills/         スキル (Claude Code と Codex 共通の正)
.claude/                Claude Code のスキル (.agents/skills の写し)、サブエージェント、フック、権限設定
.github/                Issue と PR のテンプレート、CI
```

詳しくは [docs/architecture.md](docs/architecture.md) を参照。

## ハーネス駆動開発

Claude Code に、決まった手順 (ハーネス) に沿って開発させる。

```
起票 → 見積もり → 振り分け → 実装 (サブエージェント) → レビュー (サブエージェント) → スクショ → PR → CI → マージ (人間) → 後片付け → 次の Issue
/issue-create /issue-estimate /orchestrate                                   /screenshot-review /pr-open
```

- **オーケストレーション**: メインのセッションは自分で実装せず、Issue をサブエージェントに振り分ける。Issue ごとに想定工数をサイズ (S/M/L/XL) で見積もり、サイズに合わせてモデルとエフォートを変える (S: Sonnet/low、M: Sonnet/medium、L: Opus/high、XL: 分割)。独立した Issue は最大3件まで並列に進め、実装役とは別のレビュー役が確認してから PR を出す。詳しくは [docs/orchestration.md](docs/orchestration.md)。

- **仕様**: `docs/design/game-design.md` を正とする。未決定事項はエージェントが勝手に決めず、人間に選んでもらう。決まったら `/design-decision` で反映する。
- **実装方法**: 複数の案があるときは、エージェントが選択肢を出して人間が選ぶ (`/choose-approach`)。決定は `docs/decisions/` に残る。
- **ゲート**: `Tools/gate.sh` で `.meta` の抜け、Core のビルド (コメント抜けも検出)、テストを確かめる。同じものが GitHub Actions でも PR ごとに動く。
- **フック**: 変更があるのにゲートを通していなければ、作業の終わりに自動でゲートを実行する。`main` へのコミット・push と PR のマージは止める。
- **Issue とボード**: エージェントが節目ごとに Issue へのコメント、チェック、ボードの状態を更新する (`/issue-update`)。
- **通知**: 判断待ちの Issue (`needs-decision`)・PR・gate の失敗が起きると、GitHub Actions が Teams にメンション付きで知らせる (`.github/workflows/teams-notify.yml`、[決定 0005](docs/decisions/0005-teams-mention.md))。Webhook の URL とメンション先は Secret (`TEAMS_WEBHOOK_URL`, `TEAMS_MENTION_UPN`)。
- **見た目**: `Tools/capture.sh` でシーンを撮影し、PR に貼る (`/screenshot-review`)。
- **マージ**: PR のマージは人間が行う。マージすると、エージェントが後片付け (main の更新、ブランチの削除、ボードを Done) をして次の Issue に自動で進む。Claude Code を起動したままにしておく必要がある。詳しくは [docs/orchestration.md](docs/orchestration.md) の「マージ後の自動進行」。

### 人間がやること

- Issue やボードで進み具合を見る
- `needs-decision` の Issue や会話での質問に答える (仕様、実装方法)
- PR の「判断してほしいこと」とスクリーンショットを見て、マージする

PR は、スマホでは上から「概要 → 判断してほしいこと → スクリーンショット → CI の結果」を見れば判断できるようにしている。細かい説明は PC 向けに折りたたんでいる。

### 使い方

```text
> /issue-create 駒の体力とダメージの仕組みを作りたい
> /orchestrate          # 着手できる Issue をまとめて進める
> /orchestrate 3        # Issue #3 だけ進める
```

### 初回のセットアップ

```bash
gh auth refresh -s project   # ボードの操作に必要な権限を追加する
Tools/setup-labels.sh        # Issue 用のラベルを作る
Tools/setup-board.sh         # ボードを作り、リポジトリに紐づける
Tools/gate.sh                # ゲートが通ることを確認する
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
6. `review-assets` ブランチはレビュー用スクリーンショットの置き場。`Tools/publish-shots.sh` が使う。
