#!/usr/bin/env bash
# 検証ゲート。終了コード 0 なら通過。エージェントはコミット前に必ずこれを通す。
#   1. Assets/Scripts の .meta 抜け・取り残しの検出
#   2. Core のビルド (UnityEngine 非依存・C# 9・警告はエラー扱い) とテスト
# 追加の引数は dotnet test にそのまま渡す (例: Tools/gate.sh --filter BoardPosition)
set -euo pipefail
cd "$(dirname "$0")"

echo "== [1/2] .meta check"
bash ./ensure-meta.sh --check

echo "== [2/2] dotnet test"
dotnet test Chess.Tools.slnx --nologo -v quiet "$@"

echo "== gate passed"
