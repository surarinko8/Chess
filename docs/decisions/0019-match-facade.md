# 0019 試合の状態と手番の操作は `Match<TCard>` にまとめる

- 日付: 2026-12-21
- Issue: #23
- 状態: 決定

## 問題

ターン進行と勝敗の判定 (#23) を作るにあたり、試合全体の状態 (盤、両プレイヤーの駒・コスト・手札、手番の順番、勝敗) をどう持ち、
手番の操作 (移動・ドロー・カードの使用・手番の終了) を外からどう呼ぶかを決める必要があった。
0011 の 6-A で「#23 ができたら試合の状態はそちらが持ち、MatchSession は表示と操作の橋渡しだけにする」と決めていた。
選び方で、Unity 側 (#25 の MoveController、#26 の手札、#27 の画面の流れ) と CPU・オンラインの作り方が変わる。

## 選択肢

### A. 試合のクラス `Match<TCard>` に操作をまとめる (選択)

- 内容
  - `Match<TCard>` が盤、両プレイヤーの状態 (`PlayerState<TCard>`: 駒・TurnCost・PlayerCards)、手番の順番 (TurnOrder) を持つ。
  - 操作は Start / TryMove / TryDraw / EndTurn。手番でない人の操作と、試合が終わったあとの操作は断る。
  - 盤と駒は、表示とカードの効果のためにそのまま公開する。変更は Match の操作を通す約束にする。
- よい点
  - 手番と試合の終わりの確認が Core の 1 か所にまとまり、CPU・オンライン・開発用の交互操作が同じ入口を通る。
  - docs/architecture.md の「状態の変更は操作を表すメソッドを通して行う」と合う。
- 気になる点
  - Match が大きくなりやすい。
  - MoveController を Match を通す形に直す必要がある。
  - カードの使用で、#21 の効果の適用を Match から呼ぶ形に合わせる必要がある。

### B. 試合のクラスは手番と勝敗だけを持ち、操作は既存のクラスを直接呼ぶ

- 内容: Match は Start / EndTurn / Result と、手番のプレイヤーの TurnCost・PlayerCards だけを公開する。移動は TurnActions.TryMove、ドローは PlayerCards.TryDraw を呼び出し側が直接呼ぶ。
- よい点: 小さい。今の MoveController と PlayerCards をそのまま使える。
- 気になる点: 相手のコストや手札、試合が終わったあとの操作も触れてしまう。防ぐのは呼び出し側で、入力の種類ごとに同じ確認を書くことになる。

### C. 操作を値 (コマンド) で渡す

- 内容: Match.Apply(MatchCommand) で、移動・ドロー・手番の終了・カードの使用を値として受ける。
- よい点: オンラインの送受信、リプレイ、CPU の探索に向く。
- 気になる点: 型が増える。オンラインの仕組み (#43) が未決定で、今は過剰になるおそれがある。A のメソッドが中でコマンドを作る形にすれば、後から移れる。

## 決定

A を選んだ (実装役のおすすめどおり)。細かい点は次のようにした。

- 操作には、操作した人 (PlayerSide) を付けて呼ぶ (`TryMove(actor, direction)`, `TryDraw(actor)`, `EndTurn(actor)`)。手番でない人の操作を断るには、誰の操作かを Match が知る必要があるため。
- 結果は MatchActionResult で返す。成功、手番でない、試合が終わった、動けない、コスト不足、手札が上限、引けるカードがない、を見分けられる。成功以外では状態は変わらない。
- Start の前の操作は呼び出し側の誤りなので、例外にする。
- TurnCost はプレイヤーごとに 1 つ持つ (PlayerCards が作るときに TurnCost を受け取るため)。ICostSupply は両者で共通 (Q-03)。
- 手番の始めに TurnCost.StartTurn(ターン番号) と PlayerCards.StartTurn() を必ず対で呼ぶ。ターン番号は、各自が何回目の手番かと同じになる。
- Start で両者の山札をシャッフルし、先攻に GameConfig.InitialHandSize 枚、後攻にそれより 1 枚多く、PlayerCards.DrawFree で配る。
- 盤は初期配置が済んだものを受け取る (初期配置の順番は Q-08 で未決定)。
- 勝敗 (Result) は記録せず、読むたびに MatchJudge で両者の体力から計算する。カードの効果がどこで体力を変えても、正しい結果になるようにするため。
- TurnCost と PlayerCards は PlayerState の internal にし、外からは残りのコスト・手札・枚数だけを読めるようにする。

## 影響

- Unity 側は Match のメソッドだけを呼ぶ。MoveController と MatchSession の付け替えは、別の Issue で行う。そこでは、手番の人の駒の移動先を `Match.GetMovablePositions` で取る。
- カードの使用 (TryUseCard) は、#21 の CardActions.TryUse ができてから Match に足す。手番と試合の終わりの確認 (CheckActor) を通す。
- #73 への申し送り: #21 の CardActions.TryUse は `TryUse<TCard>(PlayerCards<TCard>, TCard, CardContext) where TCard : Card` のジェネリックに直している最中。
  #73 では `Match<TCard>` に `where TCard : Card` を足して TryUseCard を足す予定。そのとき MatchTests の `Match<int>` は、テスト用のカードに書き換える。
- CPU とオンライン (#42, #43) も、操作した人を付けて Match を呼ぶ。送受信やリプレイが必要になったら、C の形を A の上に足すかを検討する。
