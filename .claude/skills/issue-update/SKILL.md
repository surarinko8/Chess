---
name: issue-update
description: 作業の進み具合に合わせて GitHub Issue とボード (GitHub Projects) を更新する。着手、受け入れ条件の達成、判断待ち、範囲の変更、PR 作成、中断のたびに使う。「Issue を更新して」「ボードを直して」と頼まれたときも使う。
---

# Issue とボードを更新する

Issue とボードは、ユーザーがスマホから進み具合を見る場所。作業の節目ごとに、その場で更新する。まとめて最後に更新しない。

コメントは1行目に**太字で状態**を書き、本文は3〜5行の箇条書きにする (スマホの通知で1行目だけ見てもわかるように)。

## 節目ごとの更新

**着手したとき**
- `gh issue edit <番号> --add-label in-progress`
- `Tools/board.sh status <番号> "In Progress"`
- コメント: `**着手しました**` + ブランチ名 + 受け入れ条件ごとの確かめ方 (どのテストで確かめるか)

**受け入れ条件を1つ満たしたとき** (テストがゲートで通ったとき)
- `Tools/issue-check.sh <番号> "<条件の文の一部>"`

**判断待ちになったとき** (`/choose-approach` や仕様の未決定事項)
- 判断用の Issue を立てる (`.github/ISSUE_TEMPLATE/decision.md`, `needs-decision`)
- `Tools/board.sh status <判断Issue> Waiting` と `Tools/board.sh status <作業中のIssue> Waiting`
- 作業中の Issue にコメント: `**判断待ち: #<判断Issue>**` + 何が決まれば再開できるか

**判断が出たとき**
- 判断 Issue に決定をコメントし、`needs-decision` を外して閉じる
- `Tools/board.sh status <作業中のIssue> "In Progress"`
- 作業中の Issue にコメント: `**再開しました**` + 決定内容と記録へのリンク

**範囲や受け入れ条件が変わったとき**
- 本文を編集する (`gh issue view <番号> --json body --jq .body` で取り、直して `gh issue edit <番号> --body-file`)
- コメント: `**範囲を変更しました**` + 変更前後と理由

**PR を出したとき**
- `gh issue edit <番号> --remove-label in-progress`
- `Tools/board.sh status <番号> "In Review"`
- コメント: `**PR を出しました: #<PR番号>**` + 判断してほしいこと (なければ「なし」)

**中断・ブロックされたとき**
- コメント: `**中断しました**` + 理由と、再開に必要なこと
- 状態は `In Progress` のまま (判断待ちなら `Waiting`)

**新しく Issue を立てたとき**
- `Tools/board.sh status <番号> Todo`

**PR がマージされたとき**
- `Tools/after-merge.sh <PR番号>` が、PR が閉じる Issue のボードを `Done` にし、`in-progress` ラベルを外す (GitHub の組み込みの自動化では `Done` にならなかったため)。手で直すときは `Tools/board.sh status <番号> Done`。

**PR がマージされずに閉じられたとき** (`/orchestrate` の手順 7)
- 「中断・ブロックされたとき」と同様に扱う。PR が閉じる予定だった Issue ごとに `Tools/board.sh status <番号> Waiting`
- コメント: `**PR #<PR番号> がマージされずに閉じられました**` + ユーザーの指示 (作り直す、Issue を閉じるなど) を待つこと
- `Waiting` の Issue は `/orchestrate` が自動で選ばない。ユーザーの指示で再開するときは `Tools/board.sh status <番号> "In Progress"` に戻す

## 注意

- 実行していないこと、確認していないことを「済み」と書かない。
- ボードがまだない (`Tools/board.env` がない) ときは、ユーザーに `Tools/setup-board.sh` の実行が必要だと伝える。
