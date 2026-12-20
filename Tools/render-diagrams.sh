#!/usr/bin/env bash
# PR に載せる Mermaid の図を、ローカルで PNG にする。(docs/decisions/0012)
#
#   Tools/render-diagrams.sh <入力.md|入力.mmd> [出力フォルダ]
#
# - .md なら ```mermaid のブロックを全部取り出し、.mmd ならファイル全体を1つの図として描く。
# - 出力フォルダの省略時は一時フォルダ。出力した PNG のパスを1行ずつ標準出力に出す。
#   そのまま Tools/publish-shots.sh <PR番号> <PNG...> に渡せる。
# - ファイル名は、図の先頭行に「%% name: クラス図」と書けばその名前、なければ <入力名>-<連番>。
#   publish-shots.sh の出力では、この名前が図の見出しになる。
#
# 図の内容は外部のサービス (mermaid.ink など) に送らない。@mermaid-js/mermaid-cli を npx で動かし、
# 描画は同梱の Chromium でこの PC の中だけで行う。
#
# 初回の注意:
# - npx が mermaid-cli を、その依存の puppeteer が Chromium (約 150MB) をダウンロードする。
#   以後はキャッシュを使う。ダウンロードのときだけネットワークが要る。
# - 版は下の MERMAID_CLI_VERSION に固定している。上げるときはここだけ書き換え、図が描けることを確かめる。
# - Node.js が必要 (ほかの Tools のスクリプトと同じ)。
set -euo pipefail
cd "$(dirname "$0")/.."

MERMAID_CLI_VERSION="12.2.0"

input="${1:?入力の .md か .mmd を指定してください}"
[[ -f "$input" ]] || { echo "入力が見つかりません: $input" >&2; exit 2; }
out="${2:-$(mktemp -d)}"
mkdir -p "$out"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

# 図ごとに $work/<名前>.mmd を作る。Markdown のコードブロックの取り出しは Node.js で行う
node -e '
const fs = require("fs");
const [input, work] = process.argv.slice(1);
const text = fs.readFileSync(input, "utf8").replace(/\r\n/g, "\n");
const base = require("path").basename(input).replace(/\.[^.]+$/, "");
const blocks = input.endsWith(".mmd")
  ? [text]
  : [...text.matchAll(/^```mermaid[ \t]*\n([\s\S]*?)^```/gm)].map(m => m[1]);
if (blocks.length === 0) { console.error("Mermaid の図が見つかりません: " + input); process.exit(3); }
const used = new Map();
blocks.forEach((b, i) => {
  const m = b.match(/^%%\s*name:\s*(.+)$/m);
  // ファイル名に使えない文字は _ にする
  let name = (m ? m[1].trim() : base + "-" + (i + 1)).replace(/[\/:*?"<>|]/g, "_");
  // 同じ名前の図が複数あると後の図が前の図を上書きするので、2つ目からは連番を付ける
  const n = (used.get(name) || 0) + 1;
  used.set(name, n);
  if (n > 1) name = name + "-" + n;
  fs.writeFileSync(require("path").join(work, name + ".mmd"), b);
});
' "$input" "$work"

for mmd in "$work"/*.mmd; do
  name="$(basename "$mmd" .mmd)"
  # スマホで拡大しても読めるよう、背景は白、解像度は2倍にする
  npx --yes "@mermaid-js/mermaid-cli@$MERMAID_CLI_VERSION" \
    -i "$mmd" -o "$out/$name.png" -b white -s 2 -q >&2
  echo "$out/$name.png"
done
