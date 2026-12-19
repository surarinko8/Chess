#!/usr/bin/env bash
# Issue / PR をボード (GitHub Projects) に載せ、状態を変える。
#
#   Tools/board.sh status <Issue/PR番号> <Todo|In Progress|Waiting|In Review|Done>
#   Tools/board.sh url
#
# ボードに載っていなければ載せてから状態を変える。ボードは Tools/setup-board.sh で作る。
set -euo pipefail
cd "$(dirname "$0")"

if [[ ! -f board.env ]]; then
  echo "ボードがありません。先に Tools/setup-board.sh を実行してください。" >&2
  exit 1
fi
# shellcheck source=/dev/null
source board.env

case "${1:-}" in
  url)
    gh project view "$PROJECT_NUMBER" --owner "$OWNER" --format json --jq .url
    ;;
  status)
    number="${2:?Issue/PR の番号を指定してください}"
    status="${3:?状態を指定してください (Todo|In Progress|Waiting|In Review|Done)}"

    # Issue と PR は同じ番号体系なので、issues API で両方の URL を取れる
    url="$(gh api "repos/{owner}/{repo}/issues/$number" --jq .html_url)"
    project_id="$(gh project view "$PROJECT_NUMBER" --owner "$OWNER" --format json --jq .id)"

    # item-add は既に載っていれば既存のアイテムを返すので、そのまま ID として使える
    item_id="$(gh project item-add "$PROJECT_NUMBER" --owner "$OWNER" --url "$url" --format json --jq .id)"

    fields="$(gh project field-list "$PROJECT_NUMBER" --owner "$OWNER" --format json)"
    field_id="$(printf '%s' "$fields" | node -e '
        const f = JSON.parse(require("fs").readFileSync(0, "utf8")).fields.find(x => x.name === "Status");
        console.log(f.id);')"
    option_id="$(printf '%s' "$fields" | node -e '
        const status = process.argv[1];
        const f = JSON.parse(require("fs").readFileSync(0, "utf8")).fields.find(x => x.name === "Status");
        const o = f.options.find(x => x.name === status);
        if (!o) { console.error("状態が見つかりません: " + status + " (" + f.options.map(x => x.name).join(", ") + ")"); process.exit(1); }
        console.log(o.id);' "$status")"

    gh project item-edit --id "$item_id" --project-id "$project_id" \
      --field-id "$field_id" --single-select-option-id "$option_id" > /dev/null
    echo "#$number → $status"
    ;;
  *)
    sed -n '2,8p' "$0"
    exit 2
    ;;
esac
