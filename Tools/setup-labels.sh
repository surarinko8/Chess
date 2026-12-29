#!/usr/bin/env bash
# GitHub リポジトリに、開発ループで使うラベルを作る (既にあれば色と説明を更新する)。
set -euo pipefail
label() { gh label create "$1" --color "$2" --description "$3" --force; }

label feature        0e8a16 "新規機能の追加"
label modify         1d76db "機能修正・仕様変更"
label clean          c5def5 "コード整理"
label fix            d93f0b "バグ修正"
label hotfix         b60205 "致命的なバグ修正"
label needs-decision fbca04 "ユーザーの判断待ち。エージェントは着手しない"
label in-progress    5319e7 "エージェントが作業中"
label area:core      0052cc "Assets/Scripts/Core のルール (dotnet test で検証)"
label area:unity     006b75 "Unity 側の表示・入力 (エディタで確認)"
label area:harness   bfdadc "AGENTS.md、スキル、ゲート、ドキュメント"
label size:S         c2e0c6 "想定工数: 小 (Sonnet / low)"
label size:M         fef2c0 "想定工数: 中 (Sonnet / medium)"
label size:L         f9d0c4 "想定工数: 大 (Opus / high)"
label size:XL        e99695 "想定工数: 特大 (分割が必要)"
