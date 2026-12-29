#!/usr/bin/env bash
# 検証ゲート (終了コード 0 なら通過) エージェントはコミット前に必ずこれを通す
#   1. Assets/Scripts の .meta 抜け・取り残しの検出
#   2. コメントの文末の「。」の検出 (Tools/check-comment-period.mjs、#103)
#   3. Core と Presentation/Layout のビルド (UnityEngine 非依存・C# 9・警告はエラー扱い) とテスト
#   4. フック (.claude/hooks/guard-bash.mjs) とスクリプトのテスト (node --test)
#   5. Teams 通知 (.github/scripts/teams-notify.mjs) のテスト (node --test)
#   6. スキルの正 (.agents/skills) と写し (.claude/skills) がそろっているかの確認 (Tools/sync-skills.sh --check)
# 追加の引数は dotnet test にそのまま渡す (例: Tools/gate.sh --filter BoardPosition)
set -euo pipefail
cd "$(dirname "$0")"

echo "== [1/6] .meta check"
bash ./ensure-meta.sh --check

echo "== [2/6] comment period check"
node check-comment-period.mjs

echo "== [3/6] dotnet test"
dotnet test Chess.Tools.slnx --nologo -v quiet "$@"

echo "== [4/6] hook tests"
node --test --test-reporter=tap hook-tests/*.test.mjs

echo "== [5/6] teams-notify tests"
node --test --test-reporter=tap ../.github/scripts/*.test.mjs

echo "== [6/6] skills sync check"
bash ./sync-skills.sh --check

echo "== gate passed"
