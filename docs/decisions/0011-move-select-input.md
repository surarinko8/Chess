# 0011 マスの選択は EventSystem で受けて interface で操作に渡し、強調表示は Okabe-Ito の青の板で見せる

- 日付: 2026-12-20
- Issue: #25
- 状態: 決定 (4-A の板の作り方、7-A のメッセージの作り方、編集中のプレビューの仕組みは 0013 で見直した)

## 問題

駒を選んで移動する操作 (#25) を作るにあたり、次を決める必要があった。盤のマスの操作はこのゲームで非常に重要で、
今後のカード (#26)・カメラ (#41)・画面の流れ (#27)・CPU・オンラインも同じ流れに乗せたいので、処理が軽く、一般的で、バグが出にくい形にする。

- 入力の受け方と、クリックした位置からマスを求める方法。
- 入力と、選んだ後の操作 (移動モード) のつなぎ方。
- 強調表示の方法と色。
- 試合の状態 (盤とコスト) の持ち主。
- コスト不足の表示 (日本語の文字をどう出すか)。

## 選択肢

### 1-A. EventSystem + Physics Raycaster + IPointerClickHandler (選択)

- 内容: カメラに Physics Raycaster、シーンに EventSystem と Input System UI Input Module を置き、盤の Collider のクリックを `IPointerClickHandler` で受ける。
- よい点: Unity の標準で一般的な形。カメラが変わっても (#41) 動く。UI のクリックと自然に共存する。タッチにもそのまま対応する。
- 気になる点: シーンに EventSystem と Raycaster が要る。

### 1-B. InputSystem_Actions で位置を取り、Camera.ScreenPointToRay を自前で呼ぶ (選ばなかった)

- よい点: 流れを自分で制御できる。
- 気になる点: UI のクリックとの競合や、タッチ・マウスの違いを自分で処理することになり、バグの元になりやすい。

### 2-A. 盤に Collider を 1 つ置き、当たった点を逆変換でマスに直す (選択)

- 内容: 盤を覆う薄い BoxCollider (周りに1マスの余白つき) を 1 つだけ置く。当たった点を盤のローカル座標に直し、`BoardLayout.TryGetSquareAt` でマスを求める。
- よい点: Collider が 1 つで軽い。盤の広さを GameConfig から決められる (Q-01)。マスの境界・盤の外・NaN の扱いを、Unity を起動せずにテストできる。
- 気になる点: 逆変換が駒の高さを無視する (盤の平面だけで決まる)。駒の頭をクリックしてもその駒のマスになるわけではなく、Collider に当たった点のマスになる。

### 2-B. マスごとに Collider を置く (選ばなかった)

- 気になる点: マスの数だけ GameObject が増え、盤の広さを変えると作り直しになる。境界の扱いを Unity 任せにするので、ゲートでテストできない。

### 3-A. 入力は「マスが選ばれた」ことを `ISquareSelectionHandler` で渡すだけにし、操作の状態 (`MoveController`) は入力を知らない (選択)

- 内容: 入力側 (`BoardInput`) は `OnSquareSelected(BoardPosition)` / `OnSelectionCleared()` を呼ぶだけ。受け側 (`MatchSession`) が `MoveController` (Unity に依存しない状態遷移) に渡し、結果を表示に反映する。
- よい点: CPU・オンライン・開発用の交互操作は、同じ interface を呼ぶ入力を足すだけで乗せられる。#26 のカードの範囲指定も、同じ「マスが選ばれた」出来事の受け手を足すだけで済む。#41 でカメラが変わっても入力側だけの変更で済む。状態遷移を Unity なしでテストできる。
- 気になる点: 型が増える (interface、状態、結果の列挙型)。

### 3-B. 入力のコンポーネントが直接 Core を呼んで移動する (選ばなかった)

- よい点: 型が少ない。
- 気になる点: 入力の方法を変えるたびに操作の処理も触ることになり、判定の置き場所が散らばる。テストしにくい。

### 4-A. 強調表示は、マスの上に半透明の板 (Quad) を重ねる (選択)

- よい点: Play していなくても出せる (撮影で確認できる)。盤は 1 つのモデルなので、マスごとにマテリアルを変える方法より簡単。生成と後片付けは BoardView と同じ約束 (0010) で扱える。
- 気になる点: 板が増える (移動先は最大 4 枚と選択中の 1 枚)。
- (0013 で見直し) 板は選ぶたびに作らず、Prefab から盤のマスの数だけ最初に作り、表示・非表示とマテリアルだけ切り替える。

### 4-B. マテリアルの差し替え / Decal (選ばなかった)

- 気になる点: 盤が 1 つのモデルでマスだけ変えられない。Decal は HDRP の設定に依存し、重い。

### 5-A. 色は Okabe-Ito (Color Universal Design) の青 (選択)

- 内容: 移動できるマスは Sky Blue (#56B4E9)、選んでいる駒のマスはより濃い Blue (#0072B2)。どちらも半透明 (マテリアルで決める。`Assets/Materials/Highlight`)。
- 理由: Okabe & Ito, "Color Universal Design (CUD)" は、色覚の多様性に配慮した配色として広く使われている。赤と緑の区別に頼らず、青みと明るさで見分けられる。
  盤の明るいマス・暗いマスのどちらの上でも見分けられることを、実装時の撮影 (Board.unity の移動モード中) で確かめた。見た目の良し悪しの最終判断は PR のスクリーンショットでユーザーが行う。
- 気になる点: 見た目の良し悪しはスクリーンショットでユーザーが判断する。色はマテリアルを直すだけで変えられる。

### 6-A. 試合の状態は、Presentation の仮の `MatchSession` が持つ (選択)

- 内容: サンプルの盤面と固定のコスト (`costPerTurn`) で始める仮の持ち主。#23 のターン進行ができたら、試合の状態はそちらが持ち、`MatchSession` は表示と操作の橋渡しだけにする。
- よい点: 小さく済み、差し替えやすい。
- 気になる点: 暫定のコードが残る (コメントに仮であることを書いた)。先攻後攻や初期配置などの未決定の仕様を、ここで決めずに済む。

### 6-B. Core に試合を持つクラスを今作る (選ばなかった)

- 気になる点: #23 とぶつかる可能性が高く、先攻後攻などの仕様の決定が先に要る。

### 7-A. コスト不足は、Screen Space - Camera の Canvas に TextMeshPro で出す (選択)

- 内容: 駒を選んだときにコストが足りなければ、移動モードに入らず、板も出さず、「コストが不足していて、移動できません」を数秒出す。
  (0013 で見直し) Canvas と文字はシーンに置き、`MessageView` は文字と表示・非表示だけを切り替える。
- よい点: docs/architecture.md の UI の方針 (Screen Space - Camera) どおりで、撮影に写る。TextMeshPro は uGUI (com.unity.ugui 2.0.0、既に入っている) に含まれ、パッケージの追加は要らない。

## フォント

日本語の文字を出すには、日本語を含むフォントが要る (TextMeshPro の標準のフォントには日本語がない)。
Noto Sans JP (SIL Open Font License 1.1、再配布できる) から、JIS X 0208 の全文字と ASCII だけを残した 2.6 MB のサブセット (Regular) を `Assets/Fonts` に置き、
動的に文字を足せる TextMeshPro のフォントアセットにした。ライセンスは `Assets/Fonts/OFL.txt`。
フォントの選択は、ユーザーが「Noto Sans JP を同梱」に決めた。代わりの案は、OS のフォントを実行時に読む形 (リポジトリは増えないが、環境に依存する) だった。
TextMeshPro の必須リソース (`Assets/TextMesh Pro`) も取り込んだ (TextMeshPro を使うのに必要)。

## 決定

1-A、2-A、3-A、4-A、5-A、6-A、7-A を選んだ。ユーザーの指示: 処理が重くならず、汎用的で一般的な方法にすること。マスの処理はこのゲームで非常に重要なので、バグなくさまざまな操作に適用できること
(interface をかませるなど)。強調表示は少し青がかったパネルで、色は国際的な規格やゲームデザインの規格で採用されているものにすること。

## 影響

- 操作の流れ (ユーザーの指定): 自分の駒をクリックすると移動モードに入り、移動できるマス (`TurnActions.GetMovablePositions`) に青い板が出る。板のマスをクリックするとそこへ移動 (`TurnActions.TryMove`) して移動モードを抜ける。
  コストが足りないときは移動モードに入らず、板も出さず、メッセージを出す。
- 移動モードの取り消し (一般的な形にした。PR でユーザーに確認する): 同じ駒をもう一度クリック、板でも駒でもないマスをクリック、盤の周りをクリック、右クリック。別の自分の駒をクリックしたときは、その駒に切り替える。
  動ける先のない駒を選んだときは、移動モードに入らず、短いメッセージを出す。
- 判定は Core に任せる。`MoveController` は、移動先の一覧を `TurnActions.GetMovablePositions` から取り、動かすのも `TurnActions.TryMove` に任せる。
- 新しい入力 (CPU・オンライン・開発用の交互操作) は `ISquareSelectionHandler` を呼ぶ。新しい操作 (#26 のカードの範囲指定) は、`MatchSession` が受け取った選択を、その操作の状態に渡す。
- `Presentation/Layout` に置いたもの: `BoardLayout.TryGetSquareAt` (逆変換)、`ISquareSelectionHandler`、`MoveController`、`SquareSelectionResult`。置き場所は 0010 の「表示の計算を同じ場所に置く」の範囲とした。
  操作の状態は Unity に依存しないので、同じ asmdef に置いてゲートでテストできる。
- Play していない状態で確認できるよう、Editor 専用のプレビュー (`Assets/Scripts/Editor/Preview/MatchScenePreview.cs`、0013) がシーンのパスで状態を選ぶ。`Assets/Scenes/Board.unity` は移動モード中、`Assets/Scenes/Review/BoardInsufficientCost.unity` はコスト不足のメッセージを出す
  (後者は撮影用に Board.unity を複製したもの。シーンは `Assets/Scripts/Editor/Setup/MoveSelectSetup.cs` で作った。Board.unity を変えたら、このメニューで作り直す)。
