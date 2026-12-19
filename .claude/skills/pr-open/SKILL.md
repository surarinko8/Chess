---
name: pr-open
description: 現在のブランチの作業を push して GitHub の PR を作る。ゲートの通過を確認し、PR テンプレートに沿って本文を書く。「PR を出して」「プルリクを作って」と頼まれたとき、または /issue-start の作業が終わったときに使う。マージはしない。
---

# PR を出す

1. 前提を確認する。
   - 今のブランチが `main` ではない。
   - `git status` で未コミットの変更がない (あればコミットするか、ユーザーに聞く)。
   - `Tools/gate.sh` が通る。
2. push する。

   ```bash
   git push -u origin HEAD
   ```

3. `.github/pull_request_template.md` に沿って本文を書く。ユーザー個人の PR の書き方 (`my-pr-style` スキル) があれば、文体はそれに合わせる。
   - 「関連 Issue」に `Closes #<番号>` を書く。
   - 「検証」には実際に実行したコマンドと結果 (テスト件数) を書く。実行していないことを実行したと書かない。
   - Unity 側の変更があれば、「エディタで確認してほしいこと」に、どのシーンで何をすれば確認できるかを書く。
4. PR を作る。タイトルはコミットと同じ `[<タグ>]<概要>` の形にする。

   ```bash
   gh pr create --base main --title "[<タグ>]<概要>" --body-file <一時ファイル>
   ```

5. Issue の `in-progress` を外す: `gh issue edit <番号> --remove-label in-progress`
6. PR の URL をユーザーに伝えて止まる。**マージはしない** (ユーザーが行う)。
