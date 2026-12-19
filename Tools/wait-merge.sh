#!/usr/bin/env bash
# 指定した PR のどれかがマージかクローズされるまで待ち、どの PR がどうなったかを出力する。
#
#   Tools/wait-merge.sh <PR番号...>
#
# 出力 (標準出力): 決着した PR ごとに「#<番号> MERGED」か「#<番号> CLOSED」。同じ回の確認で
# 複数の PR が決着していれば、すべて出力する。終了コード 0。
# 確認の間隔は環境変数 WAIT_MERGE_INTERVAL (秒、既定 60) で変えられる。
# gh のエラーは一時的なものとみなして再試行する。全 PR の確認が WAIT_MERGE_MAX_ERRORS 回
# (既定 10) 続けて失敗したら、認証切れなどとみなして終了コード 1 で終わる。
#
# /orchestrate が PR を出したあと、Claude Code の Bash ツールの run_in_background で実行する。
# 終了するとセッションが再開されるので、それをきっかけに次の作業へ進む (docs/decisions/0004)。
set -euo pipefail
cd "$(dirname "$0")"

(( $# > 0 )) || { sed -n '2,13p' "$(basename "$0")"; exit 2; }
for pr in "$@"; do
  [[ "$pr" =~ ^[0-9]+$ ]] || { echo "PR 番号は数字で指定してください: $pr" >&2; exit 2; }
done

interval="${WAIT_MERGE_INTERVAL:-60}"
max_errors="${WAIT_MERGE_MAX_ERRORS:-10}"

# 進み具合は標準エラーに出し、標準出力は結果の行だけにする (読み取りやすくするため)
echo "PR $(printf '#%s ' "$@")のマージ・クローズを待ちます (${interval} 秒ごとに確認)" >&2

# gh のエラーの内容を、結果 (標準出力) と混ぜずに受け取るための一時ファイル
errors="$(mktemp)"
trap 'rm -f "$errors"' EXIT

failed_rounds=0
while true; do
  finished=()
  any_ok=false
  for pr in "$@"; do
    # 一時的なエラー (ネットワーク、API の制限) で待つのをやめないよう、失敗は記録だけして次へ進む
    if ! state="$(gh pr view "$pr" --json state --jq .state 2> "$errors")"; then
      echo "#$pr の確認に失敗しました (再試行します): $(cat "$errors")" >&2
      continue
    fi
    any_ok=true
    case "$state" in
      MERGED|CLOSED) finished+=("#$pr $state") ;;
    esac
  done

  if (( ${#finished[@]} > 0 )); then
    printf '%s\n' "${finished[@]}"
    exit 0
  fi

  # 1つでも確認できた回は、gh 自体は使えているので失敗の連続に数えない
  if $any_ok; then
    failed_rounds=0
  else
    failed_rounds=$((failed_rounds + 1))
    if (( failed_rounds >= max_errors )); then
      echo "PR の確認に ${failed_rounds} 回続けて失敗したため、待つのをやめます。gh auth status を確認してください。" >&2
      exit 1
    fi
  fi

  sleep "$interval"
done
