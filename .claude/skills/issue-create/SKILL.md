---
name: issue-create
description: 仕様 (docs/design/game-design.md) やユーザーの依頼から、受け入れ条件つきの GitHub Issue を起票する。「Issue を立てて」「タスクに分けて」「次にやることを起票して」と頼まれたときや、作業が大きすぎて分割が必要なときに使う。
---

# Issue を起票する

1. `docs/design/game-design.md` と `docs/architecture.md` を読み、依頼がどの仕様に当たるかを確認する。
2. `gh issue list --state open` で重複がないか確認する。
3. 1 Issue は 1 PR で終わる大きさにする。大きいものは依存順に分け、本文の「関連」に前後関係を書く。
4. 仕様の未決定事項 (Q-xx) や、仕様にないルールの決定が必要なら、実装の Issue とは別に `needs-decision` の Issue を立てる。選択肢とそれぞれの影響を書き、どれかを勝手に選ばない。
5. 本文は `.github/ISSUE_TEMPLATE/task.md` の形にそろえる。受け入れ条件は、テストで確かめられる文にする。
   - よい例: 「コストが 0 のとき、移動しようとすると失敗し、駒の位置は変わらない」
   - 悪い例: 「移動がいい感じに動く」
6. 起票する。

```bash
gh issue create --title "<概要>" --label "<種類>,<領域>" --body-file <一時ファイル>
```

## ラベル

| 種類 | 意味 |
| --- | --- |
| `feature` / `modify` / `clean` / `fix` / `hotfix` | ブランチのタグと同じ |
| `needs-decision` | ユーザーの判断待ち。エージェントは実装に着手しない |

| 領域 | 意味 |
| --- | --- |
| `area:core` | `Assets/Scripts/Core` のルール。dotnet test で検証できる |
| `area:unity` | Unity 側の表示・入力。エディタでの確認が必要 |
| `area:harness` | CLAUDE.md、スキル、ゲート、ドキュメント |

| 状態 | 意味 |
| --- | --- |
| (なし) | 未着手 |
| `in-progress` | エージェントが作業中 |

ラベルが無ければ `Tools/setup-labels.sh` で作る。

起票したら、Issue の番号と URL をユーザーに伝える。
