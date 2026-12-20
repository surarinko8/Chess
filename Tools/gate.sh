#!/usr/bin/env bash
# 検証ゲート。終了コード 0 なら通過。エージェントはコミット前に必ずこれを通す。
#   1. Assets/Scripts の .meta 抜け・取り残しの検出
#   2. Core と Presentation/Layout のビルド (UnityEngine 非依存・C# 9・警告はエラー扱い) とテスト
#   3. フック (.claude/hooks/guard-bash.mjs) のテスト (node --test)
#   4. Teams 通知 (.github/scripts/teams-notify.mjs) のテスト (node --test)
# 追加の引数は dotnet test にそのまま渡す (例: Tools/gate.sh --filter BoardPosition)
set -euo pipefail
cd "$(dirname "$0")"

echo "== [1/4] .meta check"
bash ./ensure-meta.sh --check

echo "== [2/4] dotnet test"
dotnet test Chess.Tools.slnx --nologo -v quiet "$@"

echo "== [3/4] hook tests"
node --test --test-reporter=tap hook-tests/*.test.mjs

echo "== [4/4] teams-notify tests"
node --test --test-reporter=tap ../.github/scripts/*.test.mjs

echo "== gate passed"
