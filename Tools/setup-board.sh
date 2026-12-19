#!/usr/bin/env bash
# GitHub Projects のボードを作り、リポジトリに紐づける (1回だけ実行する)。
# 必要な権限: gh auth refresh -s project
# 作ったボードの番号は Tools/board.env に保存され、Tools/board.sh が使う。
set -euo pipefail
cd "$(dirname "$0")"

owner="$(gh repo view --json owner --jq .owner.login)"
repo="$(gh repo view --json nameWithOwner --jq .nameWithOwner)"
title="${1:-Chess}"

if [[ -f board.env ]]; then
  echo "既に作成済みです (Tools/board.env)。"
  cat board.env
  exit 0
fi

number="$(gh project create --owner "$owner" --title "$title" --format json --jq .number)"
gh project link "$number" --owner "$owner" --repo "$repo"

# Status の選択肢を、開発ループの状態に合わせて置き換える。
# gh CLI には選択肢を編集するコマンドがないため、GraphQL を直接呼ぶ。
field_id="$(gh project field-list "$number" --owner "$owner" --format json --jq '.fields[] | select(.name=="Status") | .id')"
gh api graphql -f query='
mutation($field: ID!) {
  updateProjectV2Field(input: {
    fieldId: $field
    singleSelectOptions: [
      { name: "Todo",        color: GRAY,   description: "未着手" }
      { name: "In Progress", color: BLUE,   description: "エージェントが作業中" }
      { name: "Waiting",     color: YELLOW, description: "ユーザーの判断待ち (needs-decision)" }
      { name: "In Review",   color: PURPLE, description: "PR を出して、ユーザーのレビュー・マージ待ち" }
      { name: "Done",        color: GREEN,  description: "完了" }
    ]
  }) { projectV2Field { ... on ProjectV2SingleSelectField { name } } }
}' -f field="$field_id" > /dev/null

printf 'OWNER=%s\nPROJECT_NUMBER=%s\n' "$owner" "$number" > board.env
echo "ボードを作成しました: $(gh project view "$number" --owner "$owner" --format json --jq .url)"

# 既にある open な Issue をボードに載せる
for n in $(gh issue list --state open --json number --jq '.[].number'); do
  ./board.sh status "$n" Todo
done
