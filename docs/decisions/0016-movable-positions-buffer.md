# 0016 移動できるマスの一覧は呼び出し側のバッファに書く

- 日付: 2026-12-21
- Issue: #58
- 状態: 決定

## 問題

`GameBoard.GetMovablePositions` は、呼ぶたびに向きの配列と結果の一覧を作っていた。クリックのたびに呼ばれるので、作り直しを減らしたい (docs/decisions/0012)。
向きの一覧は static readonly で1つにできるが、結果の一覧の返し方は Core の API の形が変わるので選ぶ必要があった。

## 選択肢

### A. 呼び出し側のバッファに書く (選択)

- 内容: `GetMovablePositions(Piece piece, List<BoardPosition> results)` の形にし、results を空にしてから上・下・左・右の順で書く。
- よい点: 呼ぶたびの生成がなくなる。
- 気になる点: 呼び出し側がバッファを持つ。results が null なら例外。

### B. 毎回新しい一覧を返す

- 内容: 今の形のまま、向きの配列だけを使い回す。
- よい点: API が変わらず、呼び出し側が単純。
- 気になる点: 呼ぶたびに一覧が作られる。

## 決定

A を選んだ。`TurnActions.GetMovablePositions` も同じ形で、コスト不足なら results を空にする。向きの一覧は static readonly で1つだけ持つ。

## 影響

- 呼び出し側 (`MoveController`) はバッファを1つ持って使い回し、外へは読み取り専用の包みで見せる。
- 結果を取っておきたい呼び出し側は、次の呼び出しで書き換わるので自分でコピーする。
