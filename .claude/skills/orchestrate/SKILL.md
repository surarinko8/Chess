---
name: orchestrate
description: オーケストレーターとして、GitHub Issue をサブエージェント (実装役・レビュー役) に振り分けて開発を進める。Issue のサイズに合わせてモデルとエフォートを変え、独立した Issue は worktree で並列に実装させる。PR を出したらマージを待ち、マージされたら後片付けをして次の Issue に進む。「開発を進めて」「Issue を片付けて」「#12 をやって」「次の Issue をやって」と頼まれたときに使う。
---

# オーケストレーション

役割と基準は `docs/orchestration.md` にある。最初に読むこと。
あなた (メインのセッション) は**自分では実装しない**。実装は実装役、確認はレビュー役に任せ、あなたは振り分けとユーザーとのやりとりを受け持つ。

## 1. 対象の Issue を決める

- 最初に、前のセッションからの続きを確かめる (Claude Code を閉じていた間のマージや、開き直したときの待ち直しのため)。
  - **マージ済みで後片付けが済んでいない PR**: `gh pr list --state merged --limit 20 --json number,headRefName` のうち、ローカルにブランチが残っているものは `Tools/after-merge.sh <PR番号>` で片付ける。終了コードが 0 以外なら、出力の理由をユーザーに知らせて止まる。
  - **マージ待ちの PR**: `gh pr list --state open --json number,closingIssuesReferences` に PR があり、`wait-merge.sh` が動いていなければ、手順 6 の 2 と同じくバックグラウンドで起動する。
- 番号を指定されたらその Issue。指定がなければ `gh issue list --state open --json number,title,labels` から選ぶ。
- 除外: `needs-decision`、`in-progress`、`size:XL`、マージ待ちの Issue (上の open の PR の `closingIssuesReferences` に含まれる Issue)、ボードが `Waiting` の Issue (判断待ちや、PR がマージされずに閉じられてユーザーの指示を待っているもの)
  - `Waiting` の Issue は `source Tools/board.env && gh project item-list "$PROJECT_NUMBER" --owner "$OWNER" --limit 1000 --format json --jq '.items[] | select(.status == "Waiting") | .content.number'` で確かめる (`--limit` を付けないと 30 件までしか返らない)。
- サイズのラベルがない Issue は、`/issue-estimate` で見積もってから進める。
- 依存関係 (本文の「関連」) と、触りそうなファイルの重なりを見て、**同時に進めてよい Issue を最大3件**選ぶ。マージ待ちの Issue に依存する Issue は、そのマージを待つ。
- 選んだ Issue とサイズ、並列か順番かをユーザーに短く伝えてから始める。
- 着手できる Issue がなければ、止まってユーザーに知らせる (残っている Issue と、着手できない理由)。マージ待ちの PR があれば、`wait-merge.sh` は動かしたままでよい (マージされたら手順 7 から続ける)。

## 2. 実装役を起動する

Issue ごとに、`docs/orchestration.md` の「サイズごとの割り当て」に従って Agent ツールで起動する。

- `subagent_type`: `implementer`
- `model`: サイズに合わせる (S/M: `sonnet`、L: `opus`)
- `effort`: サイズに合わせる (S: `low`、M: `medium`、L: `high`)
- `prompt`: Issue 番号、ブランチ名 (`<タグ>/<番号>-<内容>`)、作業ツリーの絶対パス、判断済みの事項

`isolation` は使わない。コミットと push はオーケストレーターが行うので、起動の前に次の手順で作業ツリーとブランチを用意する (詳細は `docs/orchestration.md` の「並列実行」)。

1. `git fetch -q origin` のあと、`git worktree add -b <ブランチ> ../worktrees/<番号>-<内容> origin/main` でプロジェクトの外に作業ツリーとブランチを作る。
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
- **完了**: 実装役は変更を `git add` した状態で返す (git commit / push はしない。docs/decisions/0015)。オーケストレーターが次を行ってから、4 に進む。レビューの指摘を直させて「完了」が返ったときも同じ。
  1. 作業ツリーで `git diff --cached` を読み、受け入れ条件と報告に合う差分か確かめる。`Tools/gate.sh` を実行して通ることも確かめる。合わなければ SendMessage で直させる。
  2. 報告の「コミットの分け方」に沿って、意図ごとに次を**単独のコマンドで1つずつ**実行する (`&&` や `;` でつながない)。メッセージは AGENTS.md の「コミット」の形式で、ファイルに書いておく。
     - `git reset -q` (ほかの組を外す。最初の1回)
     - `git add <パス...>`
     - `git commit -F <メッセージのファイル>`
  3. 残りの組も同じようにコミットし、`git status` で取り残しがないことを確かめてから `git push -u origin HEAD` する。

## 4. レビュー役を起動する

- `subagent_type`: `reviewer`
- `model` / `effort`: 実装役と同じサイズの割り当て
- `prompt`: Issue 番号、ブランチ名、(2回目以降は) 前回の指摘

判定が「修正が必要」なら、`[必須]` の指摘を SendMessage で実装役に渡して直させ、もう一度レビューする。

- 同じサイズの割り当てで2回差し戻されたら、1段上の割り当て (S → M → L) で実装役を起動し直す (ブランチと同じ作業ツリーのパスを渡して引き継ぐ)。
- L で2回差し戻されたら、止めてユーザーに相談する。

`[推奨]` の指摘は、直すかどうかを PR の「補足」に書いて、ユーザーに任せる。

## 5. PR を出す

レビューで承認されたら、Issue ごとに次を行う。

1. 見た目の変更があれば撮影する (`/screenshot-review`)。Unity を使うので**1件ずつ**行う。撮影の前に、メインの作業ツリーでそのブランチに切り替える (`git switch <ブランチ名>`)。ユーザーがエディタを開いていて未保存の変更がある場合は、切り替える前に確認する。
2. `/pr-open` で PR を出す。本文は実装役の結果とレビューの結果をもとに書く。
   - 「追加パッケージ」は実装役の結果から書く。
   - 「変更の詳細」に、サイズ・使ったモデルとエフォート・レビューの回数を書く。
3. `/issue-update` の「PR を出したとき」を行う。
4. ユーザーのレビュー (見た目、エディタでの動作確認) が必要な PR は、`Tools/review-checkout.sh <PR番号>` で確認用の作業フォルダに取り出し、パスをユーザーに伝える。取り出すのは origin/main の最新に PR の変更をマージした状態。Unity で開いたままでも取り出せる (Unity に戻ると読み込み直す)。
   - main とコンフリクトして止まったら (確認用フォルダは変わらない)、出力されたファイルを伝え、PR のブランチに main を取り込んで解消し、push してから取り出し直す。

`/pr-open` の最後の「止まる」は、ここでは手順 6 に進むことに読み替える。

## 6. 報告して、マージを待つ

今回の PR を全部出したら、次を行う。

1. ユーザーに Issue ごとの結果 (PR の URL、判断してほしいこと) を短く伝える。「マージすると、後片付けをして次の Issue に自動で進む」ことも伝える。
2. Bash ツールを `run_in_background: true` にして、マージ待ちの PR をまとめて待つ。

   ```bash
   Tools/wait-merge.sh <PR番号...>
   ```

   - 前から待っている `wait-merge.sh` が動いていれば、止めてから、その PR も含めて起動し直す (待つのは常に1つにする)。
   - 起動したらターンを終えてよい。PR のどれかがマージかクローズされるとコマンドが終わり、その通知でセッションが再開する。待っている間にユーザーと会話してもよい。
   - Claude Code を閉じると待つのも止まる。閉じていた間にマージされた PR は、次に `/orchestrate` を使うときに手順 1 で片付ける。

## 7. マージ後に次へ進む

`wait-merge.sh` の終了の通知を受けたら、出力を読む。1行に1つ、`#<PR番号> MERGED` か `#<PR番号> CLOSED` が出ている。

出力に出た PR は決着したので、待つ対象から外す。同じ PR を待ち直すとすぐに `MERGED` が返り、後片付けが繰り返されるため。

- **MERGED**: その PR ごとに `Tools/after-merge.sh <PR番号>` を実行する。main の更新、ブランチと worktree の片付け、PR が閉じる Issue のボードを `Done` にしてラベルを外すところまで行う。
  - 終了コードが 0 以外なら、出力の理由をユーザーに知らせて止まる。1 は未コミットの変更・detached HEAD・worktree を消せなかったなど、2 は引数の誤り、それ以外 (128 など) は git や gh の失敗。片付けてもらってから、もう一度実行する。Unity のエディタが開いていると、シーンや設定ファイルが書き換わっていて止まることがある。
- **CLOSED** (マージされずに閉じられた): 次へ進まない。
  1. その PR が閉じる予定だった Issue (`gh pr view <PR番号> --json closingIssuesReferences`) を、`/issue-update` の「PR がマージされずに閉じられたとき」に従って `Waiting` にし、コメントを付ける。手順 1 で `Waiting` の Issue は除外されるので、あとで別の PR がマージされても、この Issue が自動で選び直されることはない。
  2. まだマージ待ちの PR が残っていれば、手順 6 の 2 と同じく `wait-merge.sh` を起動し直す。
  3. 止まってユーザーに知らせる (どの PR か、Issue は開いたまま `Waiting` にしたこと)。どうするか (作り直す、Issue を閉じるなど) はユーザーの指示を待つ。
- **`wait-merge.sh` が 0 以外で終わった** (1 は PR の確認に続けて失敗した、2 は引数の誤り): 出力の理由をユーザーに知らせて止まる。1 なら `gh auth status` の確認を頼む。

MERGED と CLOSED が両方出ていたら、MERGED の後片付けをしてから、CLOSED の手順で止まる。

MERGED の後片付けが終わったら、次を行う。

1. まだマージ待ちの PR が残っていれば (出力に出た PR は除く)、手順 6 の 2 と同じく `wait-merge.sh` をバックグラウンドで起動し直す。
2. 手順 1 に戻って次の Issue を選び、手順 2 から進める。着手できる Issue がなければ、止まってユーザーに知らせる。
3. 判断が必要なところ (実装役の判断待ち、L での2回の差し戻しなど) では、今まで通り止まってユーザーに聞く。

## 注意

- 実装役とレビュー役の報告は、そのまま信じず、差分とゲートの結果を確認する (`git diff --cached`、`Tools/gate.sh`、push 後は `git log origin/<ブランチ>`、CI)。
- サブエージェントにユーザーの判断を代行させない。判断はすべてあなたがユーザーに聞く。
