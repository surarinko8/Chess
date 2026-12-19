---
name: issue-start
description: GitHub Issue の作業を始める。Issue を読み、main からブランチを切り、受け入れ条件をテストに落とす計画を立てる。「#12 をやって」「Issue 12 に着手して」「次の Issue を進めて」と頼まれたときに使う。
---

# Issue の作業を始める

引数: Issue 番号。なければ `gh issue list --state open` から、`needs-decision` と `in-progress` を除いて番号の小さい順に選び、ユーザーに確認する。

1. `gh issue view <番号> --comments` で本文とコメントを読む。
   - `needs-decision` が付いていたら着手しない。決めるべきことをユーザーに聞く。
   - 受け入れ条件があいまいなら、着手前にユーザーに確認する。
2. 作業ツリーがきれいなことを確認し、最新の main からブランチを切る。

   ```bash
   git switch main && git pull --ff-only
   git switch -c <タグ>/<番号>-<英小文字とハイフンの内容>
   gh issue edit <番号> --add-label in-progress
   ```

3. 計画を立てる。受け入れ条件ごとに、どのテストで確かめるかを決める。
   - `area:core`: `Tools/Core.Tests` に NUnit のテストを書く。
   - `area:unity`: テストで確かめられない部分は、PR の「エディタで確認してほしいこと」に回す。ルールの部分は Core に切り出してテストする。
4. テストを先に書き、`Tools/gate.sh` で失敗することを確認してから実装する。
5. 実装したら `Tools/gate.sh` を通す。`Assets` にファイルを足したら先に `Tools/ensure-meta.sh` を実行する。
6. 意図ごとにコミットする (書式は CLAUDE.md)。終わったら `/pr-open` に進む。

作業中に仕様の穴や未決定事項に当たったら、止まってユーザーに選択肢を示す。推測で埋めない。
