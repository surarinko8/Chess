---
name: issue-create
description: 仕様 (docs/design/game-design.md) やユーザーの依頼から、受け入れ条件つきの GitHub Issue を起票し、ボードに載せる。「Issue を立てて」「タスクに分けて」「次にやることを起票して」と頼まれたときや、作業が大きすぎて分割が必要なときに使う。
---

# Issue を起票する

1. `docs/design/game-design.md` と `docs/architecture.md` を読み、依頼がどの仕様に当たるかを確認する。
2. `gh issue list --state open` で重複がないか確認する。
3. 1 Issue は 1 PR で終わる大きさにする。大きいものは依存順に分け、本文の「関連」に前後関係を書く。
4. 仕様の未決定事項 (Q-xx) や仕様にないルールの決定、実装方法の選択が先に必要なら、実装の Issue とは別に `.github/ISSUE_TEMPLATE/decision.md` の形で `needs-decision` の Issue を立てる。どれかを勝手に選ばない。
5. 本文は `.github/ISSUE_TEMPLATE/task.md` の形にそろえる。スマホで読めるよう、表は使わず短い箇条書きにする。
   - 受け入れ条件は、テストで確かめられる文にする。
   - よい例: 「コストが 0 のとき、移動しようとすると失敗し、駒の位置は変わらない」
   - 悪い例: 「移動がいい感じに動く」
   - 見た目で確かめる条件には「(見た目)」と付ける。`/screenshot-review` で確認する。
6. 起票し、ボードに載せる。

   ```bash
   gh issue create --title "<概要>" --label "<種類>,<領域>" --body-file <一時ファイル>
   Tools/board.sh status <番号> Todo          # 判断用の Issue は Waiting
   ```

7. `/issue-estimate` でサイズを見積もり、ラベルと本文に記録する。XL なら分割する。
8. 起票した Issue の番号・URL・サイズをユーザーに伝える。

## ラベル

- 種類: `feature` / `modify` / `clean` / `fix` / `hotfix` (ブランチのタグと同じ)
- `needs-decision`: ユーザーの判断待ち。エージェントは実装に着手しない
- `in-progress`: エージェントが作業中
- サイズ: `size:S` / `size:M` / `size:L` / `size:XL` (`/issue-estimate` で付ける)
- 領域: `area:core` (dotnet test で検証) / `area:unity` (見た目はスクリーンショットで確認) / `area:harness` (CLAUDE.md、スキル、ゲート、ドキュメント)

ラベルが無ければ `Tools/setup-labels.sh` で作る。
