# 0038 交互操作では 2 つのカメラを切り替え、映している方のカメラに UI を付け替える

- 日付: 2026-12-31
- Issue: #145
- 状態: 決定 (カメラを 2 つにすること、設定のチェックボックス、すぐ切り替えること、Display 2 の扱いはユーザーの判断。UI の付け方は実装役が選んだ案)

## 問題

開発用の交互操作 (#14) では、1 つの画面で 1P と 2P が交代して操作する。2P の番でも 1P の視点のままでは盤の奥から操作することになる。2P は盤の反対側から見たい。

## 決定

1. カメラは 1P 用と 2P 用の 2 つを置く。2P 用は、1P の位置と向きを盤の中心のまわりに半周回したもの (斜めも真上も)。計算は `Presentation/Layout` の `CameraPose.RotatedHalfTurn`、`CameraViewSet.ForBoard(…, PlayerSide)` で、`ViewpointRule` が「どの人のカメラか」を決める。
2. 交互操作モードは、対戦の設定のアセット (`MatchSetup`) のチェックボックス「交互操作モード (開発用)」。既定はオン。エディタと開発用ビルド (`Debug.isDebugBuild`) でだけ効く。オフなら 1P の視点のまま。
3. 手番 (初期配置では置く人) が変わったら、すぐ次の人のカメラに切り替える。引き渡しの画面はない。
4. 映していない方のカメラは、エディタでは Display 2 に映す。ビルドでは `Camera.enabled = false` で描かない (HDRP で 2 つ描くと重い)。AudioListener と Physics Raycaster も映している方だけ有効にする (AudioListener が 2 つにならず、クリックが二重に届かないため)。MainCamera タグも映している方に付けるので、`Camera.main` と撮影は映している方を指す。
5. 斜め・真上の切り替え (移動モード) は、映している方の `CameraRig` が今までどおり行う。
6. UI の Canvas は Screen Space - Camera のまま (撮影のため、docs/architecture.md)。切り替えのとき、Canvas の `worldCamera` を映している方のカメラに付け替える。付け替える Canvas の一覧は `CameraSwitcher` が持つ (Find 系を使わない)。

## 選ばなかった案 (UI の付け方)

- Canvas を 1P 用・2P 用に 2 組置く: UI の Prefab と参照が倍になり、状態の同期が要る。
- UI 専用のカメラを重ねる: HDRP ではカメラを重ねる仕組み (Camera Stacking) が使えない。
- Screen Space - Overlay にする: 撮影に写らない。

## 影響

- `CameraSwitcher` (`Presentation/Board`) が 2 つの `CameraRig` を持つ。切り替えは手番・初期配置の人が変わったときだけで、毎フレームの処理は増えない。
- Display 2 を見るには Game ビューの Display を替える。ビルドでは映していない方は描かれない。
- `MatchSession` は `CameraRig` の代わりに `CameraSwitcher` を持つ。盤のシーンと撮影用シーンに、2P 用のカメラと `CameraSwitcher` を足した。
- 撮影: 2P の斜め見下ろしは `BoardObliquePlayer2Turn` (2P が先攻で何も選んでいない状態) で見られる。
- 既存の 2P 先攻の撮影シーン (`BoardObliquePlayer2First`・`BoardPlacementPlayer2First`・`BoardMoveCostMixed`) は、2P が先攻なので 2P のカメラ (反対側から) で撮られるようになった。
- `CameraSwitcher` は Awake で映していない方を先に止める。シーンには 2P のカメラが有効 (Display 2) のまま保存されるが、ビルドで最初の描画より前に 2 つ描かれない。
