---
name: orchestrate
description: オーケストレーターとして、GitHub Issue をサブエージェント (実装役・レビュー役) に振り分けて開発を進める。Issue のサイズに合わせてモデルとエフォートを変え、独立した Issue は worktree で並列に実装させる。「開発を進めて」「Issue を片付けて」「#12 をやって」「次の Issue をやって」と頼まれたときに使う。
---

# オーケストレーション

役割と基準は `docs/orchestration.md` にある。最初に読むこと。
あなた (メインのセッション) は**自分では実装しない**。実装は実装役、確認はレビュー役に任せ、あなたは振り分けとユーザーとのやりとりを受け持つ。

## 1. 対象の Issue を決める

- 番号を指定されたらその Issue。指定がなければ `gh issue list --state open --json number,title,labels` から選ぶ。
- 除外: `needs-decision`、`in-progress`、`size:XL`
- サイズのラベルがない Issue は、`/issue-estimate` で見積もってから進める。
- 依存関係 (本文の「関連」) と、触りそうなファイルの重なりを見て、**同時に進めてよい Issue を最大3件**選ぶ。
- 選んだ Issue とサイズ、並列か順番かをユーザーに短く伝えてから始める。

## 2. 実装役を起動する

Issue ごとに、`docs/orchestration.md` の「サイズごとの割り当て」に従って Agent ツールで起動する。

- `subagent_type`: `implementer`
- `model`: サイズに合わせる (S/M: `sonnet`、L: `opus`)
- `effort`: サイズに合わせる (S: `low`、M: `medium`、L: `high`)
- `isolation`: `worktree`
- `prompt`: Issue 番号、ブランチ名 (`<タグ>/<番号>-<内容>`)、判断済みの事項

`isolation: "worktree"` の作成に失敗したときは、`isolation` を付けずに次の手順にする (詳細は `docs/orchestration.md` の「並列実行」)。

1. `git fetch -q origin` のあと、`git worktree add -b <ブランチ> ../worktrees/<番号>-<内容> origin/main` でプロジェクトの外に作業ツリーを作る。
2. `prompt` に作業ツリーの絶対パスを加え、「各 Bash コマンドの先頭に `cd "<パス>" &&` を付ける」ことを伝える。

並列に進める Issue は、1つのメッセージで同時に起動する。起動したら各 Issue について次を行う。

- `gh issue edit <番号> --add-label in-progress`
- `Tools/board.sh status <番号> "In Progress"`

## 3. 実装役の結果を受け取る

実装役は「状態」を返す。

- **判断待ち**: `/choose-approach` (実装方法) か `/design-decision` (仕様) の手順で、ユーザーに選んでもらう。
  - 会話中なら AskUserQuestion で聞く。不在なら `needs-decision` の Issue を立て、ボードを `Waiting` にする (`/issue-update`)。
  - 決まったら、SendMessage で同じ実装役に決定を伝えて再開させる。
- **中断**: 理由を Issue にコメントし、ユーザーに伝える。サイズの見直しが必要なら `/issue-estimate`。
- **完了**: 4 に進む。

## 4. レビュー役を起動する

- `subagent_type`: `reviewer`
- `model` / `effort`: 実装役と同じサイズの割り当て
- `prompt`: Issue 番号、ブランチ名、(2回目以降は) 前回の指摘

判定が「修正が必要」なら、`[必須]` の指摘を SendMessage で実装役に渡して直させ、もう一度レビューする。

- 同じサイズの割り当てで2回差し戻されたら、1段上の割り当て (S → M → L) で実装役を起動し直す (ブランチは引き継ぐ)。
- L で2回差し戻されたら、止めてユーザーに相談する。

`[推奨]` の指摘は、直すかどうかを PR の「補足」に書いて、ユーザーに任せる。

## 5. PR を出す

レビューで承認されたら、Issue ごとに次を行う。

1. 見た目の変更があれば撮影する (`/screenshot-review`)。Unity を使うので**1件ずつ**行う。撮影の前に、メインの作業ツリーでそのブランチに切り替える (`git switch <ブランチ名>`)。ユーザーがエディタを開いていて未保存の変更がある場合は、切り替える前に確認する。
2. `/pr-open` で PR を出す。本文は実装役の結果とレビューの結果をもとに書く。
   - 「追加パッケージ」は実装役の結果から書く。
   - 「変更の詳細」に、サイズ・使ったモデルとエフォート・レビューの回数を書く。
3. `/issue-update` の「PR を出したとき」を行う。

## 6. 報告する

全部終わったら、ユーザーに Issue ごとの結果 (PR の URL、判断してほしいこと) を短く伝える。
続けて進められる Issue があれば、次に何をするかを提案する。

## 注意

- 実装役とレビュー役の報告は、そのまま信じず、ゲートの結果やコミットを確認する (`git log origin/<ブランチ>`、CI)。
- サブエージェントにユーザーの判断を代行させない。判断はすべてあなたがユーザーに聞く。
