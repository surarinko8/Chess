# AGENTS.md

チェスをモチーフにした 1対1 の盤上カードゲーム (Unity 6000.3 / HDRP) を開発するリポジトリ。
このファイルは Claude Code や Codex などのエージェントが作業するときのルールを定める。人間向けの説明は README.md にある。

## 正とする情報

| 知りたいこと | 見る場所 |
| --- | --- |
| ゲームの仕様・未決定事項 | `docs/design/game-design.md` |
| コードの構成・層のルール | `docs/architecture.md` |
| 実装方法の決定 | `docs/decisions/` |
| やるべき作業と進み具合 | GitHub Issues とボード (`Tools/board.sh url`) |
| 開発の進め方 | このファイル |
| サブエージェントへの振り分け・サイズの基準 | `docs/orchestration.md` |

- ルートにある企画書の docx は原本。仕様は `docs/design/game-design.md` を正とし、docx はコミットしない。
- 仕様に書かれていないこと、`未決定事項` にあることは**推測で決めない**。「ユーザーに決めてもらうこと」の節に従う。

## 開発ループ

1 Issue = 1 ブランチ = 1 PR で進める。メインのセッションは**オーケストレーター**になり、実装はサブエージェントに任せる (`docs/orchestration.md`)。

1. **Issue を起票する**: `/issue-create`。受け入れ条件つきで起票し、ボードに載せる。
2. **見積もる**: `/issue-estimate`。サイズ (S/M/L/XL) をラベルと本文に記録する。XL は分割する。
3. **振り分ける**: `/orchestrate`。サイズに合ったモデルとエフォートで実装役 (`.claude/agents/implementer.md`) を起動する。独立した Issue は worktree で並列に進める。
4. **実装する** (実装役): オーケストレーターが `main` から切った `<タグ>/<Issue番号>-<内容>` のブランチで、テストを先に書き、ゲートを通し、変更を `git add` した状態で返す。判断が必要ならオーケストレーターに返し、オーケストレーターがユーザーに聞く。
   - **コミットと push はオーケストレーターが行う** (実装役の git commit / push が自動実行の安全確認に止められるため。docs/decisions/0015)。オーケストレーターは差分とゲートを確かめてから、`git add <パス>` と `git commit -F <ファイル>` を単独のコマンドで実行し、push する。
5. **レビューする** (レビュー役, `.claude/agents/reviewer.md`): 受け入れ条件・テスト・コメント・仕様を確認する。指摘があれば実装役に戻す。
6. **見た目を見せる**: 見た目が変わるなら `/screenshot-review` (1件ずつ)。
7. **PR を出す**: `/pr-open`。CI の結果を待って PR を更新するところまでがエージェントの仕事。**マージはユーザーが行う。**
8. **マージ後に次へ進む**: オーケストレーターは `Tools/wait-merge.sh` をバックグラウンドで実行してマージを待ち、マージされたら `Tools/after-merge.sh` で後片付けをして 3 に戻る。マージされずに閉じられたときと、着手できる Issue がないときは止まってユーザーに知らせる (`docs/orchestration.md` の「マージ後の自動進行」)。

各段階で `/issue-update` に従って Issue とボードを更新する。
ユーザーに「サブエージェントを使わずに直接やって」と言われたときだけ、`/issue-start` でこのセッションが実装する。

## 検証ゲート

```bash
Tools/gate.sh                          # 全部
Tools/gate.sh --filter BoardPosition   # 一部のテストだけ (dotnet test に渡る)
```

1. `Assets/Scripts` の `.meta` 抜け・取り残しの検出 (`Tools/ensure-meta.sh --check`)
2. コメントの文末の「。」の検出 (`Tools/check-comment-period.mjs`)。`Assets` と `Tools` の C#、`Tools` の `.sh` / `.mjs`、`.claude/hooks` の `.mjs` で、行頭がコメントの行 (`//`、`///`、` *`、`#`) が「。」で終わっていれば、ファイルと行番号を出して失敗する。
3. `Tools/Chess.Tools.slnx` のビルドとテスト。Core (`Assets/Scripts/Core`) と表示用の計算 (`Assets/Scripts/Presentation/Layout`) を netstandard2.1 / C# 9 / 警告はエラー扱い でビルドするので、`UnityEngine` の参照、新しすぎる構文、public なメンバーの `<summary>` 抜けで失敗する。

同じゲートが GitHub Actions (`.github/workflows/gate.yml`) でも PR ごとに動き、結果が PR の Checks に出る。

ゲートが失敗したら、原因を直す。テストを消したり、assert を弱めたり、`[Ignore]` で飛ばしたりして通さない。
仕様の解釈がわからなくて直せないときは、作業を止めてユーザーに聞く。

通知: 判断待ちの Issue (`needs-decision`)・下書きでない PR・gate の失敗は、GitHub Actions (`.github/workflows/teams-notify.yml`) が Teams にメンション付きで通知する (`docs/decisions/0005`)。URL とメンション先は Secret にあり、エージェントは Webhook に直接送らない。

## コードのルール

- ルール (盤、コスト、カード、デッキ、ターン、勝敗) は `Assets/Scripts/Core` に書く。`UnityEngine` を参照しない。
- 表示の取り決めのうち Unity の型を使わずに計算できるもの (盤のマスと位置・向きの対応など) は `Assets/Scripts/Presentation/Layout` に書く。Core と同じく `UnityEngine` を参照しない (docs/decisions/0010)。
- Core に入れる値のうち仕様で決まっていないもの (盤の広さ、体力、コスト量、引き分けのターン数) は、設定として外から渡す。勝手な値を定数に埋め込まない。
- 乱数は注入する。テストではシードや決まった並びで固定する。
- ゲームの処理は軽く保つ。モデルの読み込みなど避けられないもの以外で、重くなる書き方をしない (docs/decisions/0012)。 ユーザーが選んだうえで使う場合 (docs/decisions や Issue に記録したもの) は除く。
  - 操作のたびに GameObject を生成・破棄しない。最初に作って使い回す (Prefab とプール)。表示は差分だけ更新する。
  - 毎フレームの処理 (`Update`) は、必要な間だけにする。時間を待つだけならコルーチンなどを使う。
  - 編集中の表示のための処理 (`[ExecuteAlways]` など) をゲームのスクリプトに入れない。Editor 専用のスクリプトに分ける。
  - UI はシーンか Prefab に置き、実行時はコードで組み立てない。
  - すぐに直せない軽量化は、Issue に起票して後で直す。
- `Assets` 配下にファイルやフォルダを追加・移動・削除したら `Tools/ensure-meta.sh` を実行し、`.meta` も一緒にコミットする。
- `.unity` や `.prefab` などのシーン・アセットは、ユーザーの指示がない限り手で書き換えない。正は Prefab とシーンで、スクリプトで組み立て直さない。Prefab の作成・修正は、Editor スクリプト (`PrefabUtility`) を Unity の batchmode `-executeMethod` で1回実行して行い、スクリプトは残さない (docs/decisions/0017)。
- テスト名は日本語で、何を確かめるかがわかるように書く (例: `Step_上下左右に1マス進む`)。

### コメント

読む人がコードを追わなくても、何のためのものかわかるようにする。

- **クラス・構造体・列挙型・インターフェース**: `/// <summary>` で、何を表すか・何の責務を持つかを書く。ゲームの仕様に対応するなら、仕様のどの部分か (`docs/design/game-design.md` の節や Q-xx) も書く。
- **メソッド・プロパティ・フィールド・定数**: public か private かに関係なく `/// <summary>` を付ける。引数や戻り値に条件があれば `<param>` / `<returns>`、例外を投げるなら `<exception>` も書く。
- **わかりにくい処理**: 処理のまとまりの前に、**なぜ**そうしているかを `//` で書く。対象の例: 計算式、条件分岐の意図、順番に意味がある処理、Unity の制約への対処、パフォーマンスのための工夫。
- コードを読めばわかることは書かない (`i++; // i を増やす` のようなもの)。
- `docs/decisions/` の決定に基づく箇所には、その番号を書く (例: `// docs/decisions/0002 によりカードの効果は部品の組み合わせで表す`)。
- Core の public なメンバーの `<summary>` 抜けはゲートで検出される。それ以外 (private、Unity 側) はゲートで検出されないので、PR を出す前に自分で確認する。

## ユーザーに決めてもらうこと

次のときは自分で決めず、ユーザーに選択肢を示して選んでもらう。

- **仕様**: `docs/design/game-design.md` の未決定事項 (Q-xx)、仕様に書かれていないゲームのルール (先攻後攻、手札の上限、デッキの枚数など)、仕様どうしの矛盾。決まったら `/design-decision`。
- **実装方法**: 妥当な案が2つ以上あり、選び方で後の作業が変わるもの (データの持ち方、責務の分け方、Unity の仕組みの選び方、パッケージの追加など)。`/choose-approach` で選んでもらい、`docs/decisions/` に記録する。
- **Unity 特有の重い処理・好ましくない処理**: 上の「ゲームの処理は軽く保つ」に反する書き方や、`[ExecuteAlways]`、`Find` 系、`SendMessage`、毎フレームの処理、大量の生成・破棄など、Unity 独自の仕組みで負荷や不具合の元になりやすいものを使うとき。軽い代わりの案と並べて選んでもらう。
- **見た目の良し悪し**: スクリーンショットを見せて判断してもらう。

会話中なら AskUserQuestion で聞く。ユーザーが不在のときや後で決めたいときは、`needs-decision` の Issue を立ててボードを `Waiting` にする。

## Issue とボード

Issue とボードは、ユーザーがスマホから進み具合を見る場所。`/issue-update` に従い、着手・受け入れ条件の達成・判断待ち・範囲の変更・PR 作成・中断の**節目ごとにその場で**更新する。

- ボードの状態: `Todo` → `In Progress` → (`Waiting`) → `In Review` → `Done`
- 操作: `Tools/board.sh status <番号> <状態>`、受け入れ条件のチェックは `Tools/issue-check.sh <番号> <文字列>`
- コメントは1行目を太字の状態にし、本文は短い箇条書きにする。

## 見た目のレビュー

Unity の見た目は、スクリーンショットでユーザーに確認してもらう (`/screenshot-review`)。

- `Tools/capture.sh [シーン...]` で撮る。エディタが開いていればエディタで、閉じていれば batchmode で撮る。
- `Tools/publish-shots.sh <PR番号> <画像...>` で GitHub に上げ、出力された Markdown を PR に貼る。スマホアプリでは private リポジトリの画像が本文に表示されないので、「画像を開く」リンクを付けている。
- 会話中は、SendUserFile でユーザーの端末にも画像を送る。
- ユーザーのレビュー (見た目、エディタでの動作確認) が必要な PR は、PR を出したあと `Tools/review-checkout.sh <PR番号>` で固定の確認用フォルダ (`../worktrees/review`) に取り出し、パスをユーザーに伝える。
- 取り出すのは、origin/main の最新に PR の変更をマージした状態 (結合した状態)。マージのコミットは手元だけのもので、push せず、ブランチも作らない。main とコンフリクトするときは確認用フォルダを変えずに止まり、コンフリクトしたファイルを出すので、PR のブランチで解消してから取り出し直す。
- 確認用フォルダはレビュー専用で、取り出すたびに Unity が書き換えたファイルを捨てる (Library は残す)。Unity で開いたままでも取り出せる。Unity に戻ると読み込み直す。
- 撮影できるのはカメラに写るものだけ。UI は Canvas を Screen Space - Camera にする (`docs/architecture.md`)。

## PR

スマホでも PC でも確認しやすくする。詳細は `/pr-open`。

- 上から「概要 (3行以内) → 判断してほしいこと → 対応Issue → スクリーンショット → 構造とフロー (UML) → 追加パッケージ → 動作確認」。細かい説明は `<details>` に折りたたむ。
- 追加パッケージには、その変更で使ったライブラリ・パッケージ (新しく追加したものと、既にあるが初めて使うもの) を、概要とプロジェクト内での用途とともに書く。
- 構造とフロー (UML): コードの構造が変わる PR はクラス図、処理の流れが変わる PR はシーケンス図か状態遷移図を、Mermaid で書く。スマホアプリでは Mermaid が表示されないことがあるので、同じ図を画像にして「画像を開く」リンクも付ける (docs/decisions/0012)。変わらない PR は「なし」と書く。
- 表は使わず、短い箇条書きにする。
- 確認していないことにチェックを付けない。

## Git

- ブランチ: `<タグ>/<Issue番号>-<内容>`。タグは `feature` (新規機能) / `modify` (仕様変更) / `clean` (整理) / `fix` (バグ修正) / `hotfix` (致命的なバグ修正)。
- PR のベースは `main`。
- `main` に直接コミット・push しない。PR をマージしない。
- `review-assets` ブランチはスクリーンショット置き場。`Tools/publish-shots.sh` 以外で触らない。

### コミット

1行目を `[<タグ>]<概要>` とし、概要は日本語で書く。詳細があれば2行目を空けて3行目から書く。

| タグ | 用途 |
| --- | --- |
| `add` | 新規機能の追加 |
| `modify` | 機能修正・仕様変更 |
| `clean` | コード整理 |
| `fix` | バグ修正 |
| `hotfix` | 致命的なバグ修正 |
| `init` | 初期設定 |

例:

```
[add]コストを移動・ドロー・カード使用で共用する仕組みを追加 #12

1ターンのコスト量は未決定 (Q-03) のため、GameConfig から渡す形にした。
```

- 1コミットには1つの意図だけを入れる。ゲートを通っていない状態でコミットしない。
- Issue に関係するコミットには `#<番号>` を入れる。

## 環境

- Unity 6000.3.15f1 (HDRP)。インストール先が違う場合は環境変数 `UNITY_EDITOR` で `Unity.exe` を指定する。
- .NET SDK 9 以上 (`dotnet test` 用)
- GitHub CLI (`gh`)。リポジトリは `surarinko8/Chess` (private)。ボードの操作には `project` スコープが必要 (`gh auth refresh -s project`)。
- Node.js (スクリプト内の JSON 処理に使う)
- シェルは Git Bash。スクリプトは `Tools/*.sh`。

## Codex で作業するとき

Codex ではフック (`.claude/settings.json`) もサブエージェント (`.claude/agents`) も動かない。Claude Code が自動で守っていることを、自分で守る (docs/decisions/0029)。

- フックが止めてくれないので、次を自分でしない: `main` へのコミット・push、PR のマージ、force push、`git add -f`。
- フックが流してくれないので、作業を終える前に `Tools/gate.sh` を自分で流し、通ることを確かめる。
- サブエージェントがないときは、`/issue-start` の手順で自分で実装する。終えたら `.claude/agents/reviewer.md` の観点で、自分の変更を見直す。
- スキルは `.agents/skills/<名前>/SKILL.md` にある。`/<名前>` と書かれているものは、同じ名前のスキルを使う (Codex では `$<名前>` でも呼べる)。
- 文書の中の Claude Code の道具の名前は、次のように読み替える。
  - `AskUserQuestion`: チャットで選択肢を示して聞く。`preview` はコード例を本文に書く。
  - `Agent`・`SendMessage`: サブエージェントがないので使わない。自分で実装・レビューし、直すときも自分で直す。
  - `SendUserFile`: ファイルを端末へ送れないときは、パスを知らせる。
  - `Skill`: スキルの `SKILL.md` を読んで手順に従う。
