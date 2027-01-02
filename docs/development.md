# 開発の進め方

AI エージェント (Claude Code、Codex) に、決まった手順 (ハーネス) に沿って開発させる仕組みの説明。README から移した。エージェントが従うルールそのものは [AGENTS.md](../AGENTS.md) にある。

## ハーネス駆動開発

Claude Code に、決まった手順 (ハーネス) に沿って開発させる。

```
起票 → 見積もり → 振り分け → 実装 (サブエージェント) → レビュー (サブエージェント) → スクショ → PR → CI → マージ (人間) → 後片付け → 次の Issue
/issue-create /issue-estimate /orchestrate                                   /screenshot-review /pr-open
```

- **オーケストレーション**: メインのセッションは自分で実装せず、Issue をサブエージェントに振り分ける。Issue ごとに想定工数をサイズ (S/M/L/XL) で見積もり、サイズに合わせてモデルとエフォートを変える (S: Sonnet/low、M: Sonnet/medium、L: Opus/high、XL: 分割)。独立した Issue は最大3件まで並列に進め、実装役とは別のレビュー役が確認してから PR を出す。詳しくは [docs/orchestration.md](orchestration.md)。

- **仕様**: `docs/design/game-design.md` を正とする。未決定事項はエージェントが勝手に決めず、人間に選んでもらう。決まったら `/design-decision` で反映する。
- **実装方法**: 複数の案があるときは、エージェントが選択肢を出して人間が選ぶ (`/choose-approach`)。決定は `docs/decisions/` に残る。
- **ゲート**: `Tools/gate.sh` で `.meta` の抜け、Core のビルド (コメント抜けも検出)、テストを確かめる。同じものが GitHub Actions でも PR ごとに動く。
- **フック**: 変更があるのにゲートを通していなければ、作業の終わりに自動でゲートを実行する。`main` へのコミット・push と PR のマージは止める。
- **Issue とボード**: エージェントが節目ごとに Issue へのコメント、チェック、ボードの状態を更新する (`/issue-update`)。
- **通知**: 判断待ちの Issue (`needs-decision`)・PR・gate の失敗が起きると、GitHub Actions が Teams にメンション付きで知らせる (`.github/workflows/teams-notify.yml`、[決定 0005](decisions/0005-teams-mention.md))。Webhook の URL とメンション先は Secret (`TEAMS_WEBHOOK_URL`, `TEAMS_MENTION_UPN`)。
- **見た目**: `Tools/capture.sh` でシーンを撮影し、PR に貼る (`/screenshot-review`)。
- **マージ**: PR のマージは人間が行う。マージすると、エージェントが後片付け (main の更新、ブランチの削除、ボードを Done) をして次の Issue に自動で進む。Claude Code を起動したままにしておく必要がある。詳しくは [docs/orchestration.md](orchestration.md) の「マージ後の自動進行」。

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
