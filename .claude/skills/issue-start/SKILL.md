---
name: issue-start
description: GitHub Issue の作業を始める。Issue を読み、main からブランチを切り、Issue とボードを更新し、受け入れ条件をテストに落とす計画を立てて実装する。「#12 をやって」「Issue 12 に着手して」「次の Issue を進めて」と頼まれたときに使う。
---

# Issue の作業を始める

通常の開発は `/orchestrate` でサブエージェントに任せる。このスキルは、ユーザーに「サブエージェントを使わずにこのセッションで直接やって」と頼まれたときに使う。

引数: Issue 番号。なければ `gh issue list --state open` から、`needs-decision` と `in-progress` を除いて番号の小さい順に選び、ユーザーに確認する。

1. `gh issue view <番号> --comments` で本文とコメントを読む。
   - `needs-decision` が付いていたら着手しない。決めるべきことをユーザーに聞く。
   - 受け入れ条件があいまいなら、着手前にユーザーに確認する。
2. 作業ツリーがきれいなことを確認し、最新の main からブランチを切る。

   ```bash
   git switch main && git pull --ff-only
   git switch -c <タグ>/<番号>-<英小文字とハイフンの内容>
   ```

3. 計画を立てる。受け入れ条件ごとに、どう確かめるかを決める。
   - ルール: `Tools/Core.Tests` の NUnit テスト。
   - 見た目: `/screenshot-review` でスクリーンショット。ルールの部分は Core に切り出してテストする。
   - 実装方法が複数考えられるところは、ここで洗い出して `/choose-approach` で選んでもらう。
4. `/issue-update` の「着手したとき」を行う (ラベル、ボード、計画のコメント)。
5. テストを先に書き、`Tools/gate.sh` で失敗することを確認してから実装する。
   - コメントのルール (AGENTS.md の「コメント」) に従う。
   - `Assets` にファイルを足したら `Tools/ensure-meta.sh` を実行する。
6. 受け入れ条件を1つ満たすごとに `Tools/gate.sh` を通し、`/issue-update` でチェックを付ける。
7. 意図ごとにコミットする (書式は AGENTS.md)。終わったら `/pr-open` に進む。

作業中に仕様の穴や未決定事項に当たったら、止まってユーザーに選択肢を示す。推測で埋めない。
