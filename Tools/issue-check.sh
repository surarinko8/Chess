#!/usr/bin/env bash
# Issue 本文のチェックボックスにチェックを付ける (受け入れ条件を満たしたときに使う)。
#
#   Tools/issue-check.sh <Issue番号> <チェックボックスの文に含まれる文字列>
#
# 一致するチェックボックスが1つでなければ何も変更せずに失敗する。
set -euo pipefail
number="${1:?Issue 番号を指定してください}"
text="${2:?チェックするチェックボックスの文字列を指定してください}"

tmp="$(mktemp)"
trap 'rm -f "$tmp"' EXIT
gh issue view "$number" --json body --jq .body > "$tmp"

node -e '
  const fs = require("fs");
  const [file, text] = process.argv.slice(1);
  const lines = fs.readFileSync(file, "utf8").split("\n");
  const hits = lines.map((l, i) => [l, i]).filter(([l]) => /^\s*- \[ \]/.test(l) && l.includes(text));
  if (hits.length !== 1) {
    console.error(`未チェックで "${text}" を含むチェックボックスが ${hits.length} 件あります。1件に絞れる文字列を指定してください。`);
    process.exit(1);
  }
  const [line, index] = hits[0];
  lines[index] = line.replace("- [ ]", "- [x]");
  fs.writeFileSync(file, lines.join("\n"));
  console.log(lines[index].trim());
' "$tmp" "$text"

gh issue edit "$number" --body-file "$tmp" > /dev/null
