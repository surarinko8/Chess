#!/usr/bin/env bash
# Unity のシーンをレビュー用に撮影する。
#
#   Tools/capture.sh [-o 出力先] [-w 幅] [-h 高さ] [-c カメラ名] [シーン.unity ...]
#
# シーンを省略すると Tools/review-scenes.txt のシーンを撮る。PNG は出力先 (既定: ReviewShots/<日時>/) に保存される。
# - エディタでこのプロジェクトを開いているとき: エディタに依頼ファイルを渡して撮影する (未保存のシーンがあると撮影しない)
# - 閉じているとき: Unity を batchmode で起動して撮影する (初回は起動に数分かかる)
# 撮影の処理本体は Assets/Scripts/Editor/Review/ReviewCapture.cs。
set -euo pipefail
cd "$(dirname "$0")/.."

out="ReviewShots/$(date +%Y%m%d-%H%M%S)"
width=1280
height=720
camera=""
while getopts "o:w:h:c:" opt; do
  case "$opt" in
    o) out="$OPTARG" ;;
    w) width="$OPTARG" ;;
    h) height="$OPTARG" ;;
    c) camera="$OPTARG" ;;
    *) sed -n '2,12p' "$0"; exit 2 ;;
  esac
done
shift $((OPTIND - 1))

scenes=("$@")
if (( ${#scenes[@]} == 0 )); then
  mapfile -t scenes < <(grep -vE '^\s*(#|$)' Tools/review-scenes.txt | tr -d '\r')
fi

request_dir="Temp/ReviewCapture"
mkdir -p "$request_dir"
id="$(date +%s)-$$"

# 依頼の JSON は node で組み立てる (パスに日本語や空白が入ってもエスケープを間違えないため)
request_json="$(node -e '
  const [id, out, w, h, cam, ...scenes] = process.argv.slice(1);
  console.log(JSON.stringify({ id, scenes, width: +w, height: +h, outDir: out, camera: cam }));
' "$id" "$out" "$width" "$height" "$camera" "${scenes[@]}")"

# Unity はプロジェクトを開いている間 Temp/UnityLockfile を排他的に開いている。開けなければエディタが起動中と判断する。
editor_open=false
if [[ -e Temp/UnityLockfile ]] && ! ( exec 3>>Temp/UnityLockfile ) 2>/dev/null; then
  editor_open=true
fi

response="$request_dir/response.json"
rm -f "$response"

if $editor_open; then
  echo "Unity エディタが開いているため、エディタに撮影を依頼します。"
  echo "(エディタがバックグラウンドで止まっている場合は、一度ウィンドウを選択してください)"
  printf '%s' "$request_json" > "$request_dir/request.json.tmp"
  mv "$request_dir/request.json.tmp" "$request_dir/request.json"
  for _ in $(seq 1 300); do
    [[ -e "$response" ]] && break
    sleep 1
  done
  if [[ ! -e "$response" ]]; then
    rm -f "$request_dir/request.json"
    echo "5分待っても撮影が終わりませんでした。エディタがコンパイルエラーで止まっていないか確認してください。" >&2
    exit 1
  fi
else
  version="$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt | tr -d '\r')"
  unity="${UNITY_EDITOR:-/c/Program Files/Unity/Hub/Editor/$version/Editor/Unity.exe}"
  if [[ ! -x "$unity" ]]; then
    echo "Unity $version が見つかりません: $unity (UNITY_EDITOR で指定できます)" >&2
    exit 1
  fi
  echo "Unity を batchmode で起動して撮影します。"
  # Unity は起動時と終了時にプロジェクトの Temp/ を消すので、依頼と結果はプロジェクトの外に置く
  batch_dir="$(mktemp -d)"
  trap 'rm -rf "$batch_dir"' EXIT
  printf '%s' "$request_json" > "$batch_dir/request.json"
  response="$batch_dir/response.json"
  # -nographics を付けると描画できないので付けない。ログは Logs/review-capture.log
  "$unity" -batchmode -projectPath . \
    -executeMethod Chess.Editor.Review.ReviewCapture.CaptureFromCommandLine \
    -reviewRequest "$(cygpath -w "$batch_dir/request.json")" \
    -reviewResponse "$(cygpath -w "$response")" \
    -logFile Logs/review-capture.log || true
  if [[ ! -e "$response" ]]; then
    echo "撮影に失敗しました。Logs/review-capture.log を確認してください。" >&2
    grep -E "error|Exception" Logs/review-capture.log | tail -10 >&2 || true
    exit 1
  fi
fi

# 結果を表示する。成功なら保存した PNG のパスを1行ずつ出す
node -e '
  const r = JSON.parse(require("fs").readFileSync(process.argv[1], "utf8"));
  if (!r.ok) { console.error("撮影に失敗しました: " + r.error); process.exit(1); }
  for (const f of r.files) console.log(f);
' "$response"
