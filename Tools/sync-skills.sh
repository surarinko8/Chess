#!/usr/bin/env bash
# スキルの正 (.agents/skills) を Claude Code が読む場所 (.claude/skills) へ写す。
# docs/decisions/0029 により、スキルは Codex と共通の .agents/skills を正にする。
#   Tools/sync-skills.sh          .agents/skills の内容で .claude/skills を作り直す
#   Tools/sync-skills.sh --check  差があれば、直すコマンドを出して終了コード 1
# 環境変数 SKILLS_ROOT でリポジトリのルートを差し替えられる (テスト用)。
set -euo pipefail

root="${SKILLS_ROOT:-$(cd "$(dirname "$0")/.." && pwd)}"
src="$root/.agents/skills"
dst="$root/.claude/skills"

if [ ! -d "$src" ]; then
  echo "$src がありません" >&2
  exit 1
fi

if [ "${1:-}" = "--check" ]; then
  # CRLF と LF の違いは改行コードの自動変換によるものなので、差とみなさない
  if [ -d "$dst" ] && diff -r --strip-trailing-cr "$src" "$dst" >/dev/null 2>&1; then
    exit 0
  fi
  echo "スキルが .agents/skills と .claude/skills でそろっていません。次を実行して .claude/skills も git add してください:" >&2
  echo "  Tools/sync-skills.sh" >&2
  exit 1
fi

# 消したスキルが写した側に残らないよう、作り直す
rm -rf "$dst"
mkdir -p "$dst"
cp -R "$src"/. "$dst"/
echo "スキルを写しました: $dst"
