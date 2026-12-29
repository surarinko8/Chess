#!/usr/bin/env bash
# 検証ゲート。終了コード 0 なら通過。エージェントはコミット前に必ずこれを通す。
#   1. Assets/Scripts の .meta 抜け・取り残しの検出
#   2. Core と Presentation/Layout のビルド (UnityEngine 非依存・C# 9・警告はエラー扱い) とテスト
#   3. フック (.claude/hooks/guard-bash.mjs) とスクリプトのテスト (node --test)
#   4. Teams 通知 (.github/scripts/teams-notify.mjs) のテスト (node --test)
#   5. スキルの正 (.agents/skills) と写し (.claude/skills) がそろっているかの確認 (Tools/sync-skills.sh --check)
# 追加の引数は dotnet test にそのまま渡す (例: Tools/gate.sh --filter BoardPosition)
set -euo pipefail
cd "$(dirname "$0")"

echo "== [1/5] .meta check"
bash ./ensure-meta.sh --check

echo "== [2/5] dotnet test"
dotnet test Chess.Tools.slnx --nologo -v quiet "$@"

echo "== [3/5] hook tests"
node --test --test-reporter=tap hook-tests/*.test.mjs

echo "== [4/5] teams-notify tests"
node --test --test-reporter=tap ../.github/scripts/*.test.mjs

echo "== [5/5] skills sync check"
bash ./sync-skills.sh --check

echo "== gate passed"
