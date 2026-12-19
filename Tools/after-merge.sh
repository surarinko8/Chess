#!/usr/bin/env bash
# マージされた PR の後片付けをする。/orchestrate が wait-merge.sh でマージを検知したあとに実行する。
#
#   Tools/after-merge.sh <PR番号>
#
# 1. 作業ツリーに未コミットの変更 (追跡していないファイルを含む) があるか、detached HEAD なら、
#    何もせずに終了コード 1。そうでなければ今のブランチ名を出力する
# 2. main に切り替えて git pull --ff-only と git fetch --prune
# 3. PR のブランチのローカルブランチを削除する。そのブランチを使っている worktree があれば先に削除する
#    (このスクリプトを実行している作業ツリーは消さない)。最後に git worktree prune
# 4. PR が閉じる Issue のボードを Done にし、in-progress ラベルを外す
#
# 3・4 の一部ができなかったときは、残りを進めてから終了コード 1 で終わる (何ができなかったかを出力する)。
set -euo pipefail
cd "$(dirname "$0")/.."

pr="${1:?PR 番号を指定してください}"
[[ "$pr" =~ ^[0-9]+$ ]] || { echo "PR 番号は数字で指定してください: $pr" >&2; exit 2; }

# ---- 1. 未コミットの変更の確認
# main に切り替えるとユーザーやエージェントの作業が見えなくなったり、切り替えに失敗して中途半端な状態に
# なったりするため、変更が1つでもあれば何もしない。追跡していないファイルも作業の途中とみなす。
if [[ -n "$(git status --porcelain)" ]]; then
  echo "作業ツリーに未コミットの変更があるため、main に切り替えずに止めます。コミットするか片付けてから、もう一度実行してください。" >&2
  git status --short >&2
  exit 1
fi

# どのブランチから main に切り替えたかを後で追えるよう、切り替える前に出力しておく。
# detached HEAD のまま切り替えると、どのブランチからも参照されていないコミットを見失うため止める。
current="$(git branch --show-current)"
if [[ -z "$current" ]]; then
  echo "detached HEAD ($(git log --oneline -1)) のため、main に切り替えずに止めます。必要ならブランチを作ってから、もう一度実行してください。" >&2
  exit 1
fi
echo "今のブランチ: $current"

# 1回の gh 呼び出しで、状態・ブランチ名・閉じる Issue の番号 (空白区切り) を1行ずつ受け取る
info="$(gh pr view "$pr" --json state,headRefName,closingIssuesReferences \
  --jq '.state, .headRefName, (.closingIssuesReferences | map(.number | tostring) | join(" "))')"
# 閉じる Issue がないと3行目は空になり、$(...) が末尾の改行ごと落とすため、最後の read は失敗してよい
{ read -r state; read -r branch; read -r issues || true; } <<< "$info"

if [[ "$state" != MERGED ]]; then
  echo "PR #$pr はマージされていません (状態: $state)。後片付けはしません。" >&2
  exit 1
fi

# 片付けの一部が失敗しても、ボードの更新などの残りは進める。失敗があったかを最後の終了コードに反映する
problems=()

# ---- 2. main の更新
git switch -q main
git pull -q --ff-only
git fetch -q --prune
echo "main を更新しました: $(git log --oneline -1)"

# ---- 3. ブランチと worktree の片付け

# 指定したローカルブランチをチェックアウトしている worktree のパスを、1行に1つ出力する。
# パスに日本語が入っても引用符で囲まれないよう、-z (NUL 区切り) の出力を読む
worktrees_on() {
  local line path=""
  while IFS= read -r -d '' line; do
    case "$line" in
      "worktree "*) path="${line#worktree }" ;;
      "branch refs/heads/$1") printf '%s\n' "$path" ;;
    esac
  done < <(git worktree list --porcelain -z)
}

here="$(git rev-parse --show-toplevel)"
if [[ "$branch" == main ]]; then
  echo "PR のブランチが main のため、ブランチは消しません。"
elif git show-ref --verify --quiet "refs/heads/$branch"; then
  while IFS= read -r path; do
    if [[ "$path" == "$here" ]]; then
      problems+=("このスクリプトを実行している作業ツリーが $branch を使っているため、消しませんでした")
      continue
    fi
    # --force を付けないので、未コミットの変更が残っている worktree は消さずに失敗する (作業を消さないため)
    if git worktree remove "$path"; then
      echo "worktree を削除しました: $path"
    else
      problems+=("worktree を削除できませんでした: $path")
    fi
  done < <(worktrees_on "$branch")

  # マージ済みなので -d で消せるはず。消せないなら main に入っていないコミットがあるので -D はしない
  if git branch -q -d "$branch"; then
    echo "ローカルブランチを削除しました: $branch"
  else
    problems+=("ローカルブランチを削除できませんでした: $branch")
  fi
else
  echo "ローカルにブランチ $branch はありません。"
fi
git worktree prune
echo "worktree の記録を整理しました (git worktree prune)"

# ---- 4. Issue とボードの更新
# GitHub の組み込みの自動化では、Issue が閉じてもボードが Done にならなかったため、ここで Done にする
if [[ -z "$issues" ]]; then
  echo "PR #$pr が閉じる Issue はありません。"
fi
for number in $issues; do
  if ! Tools/board.sh status "$number" Done; then
    problems+=("#$number のボードを Done にできませんでした")
  fi
  if gh issue edit "$number" --remove-label in-progress > /dev/null; then
    echo "#$number の in-progress ラベルを外しました"
  else
    problems+=("#$number の in-progress ラベルを外せませんでした")
  fi
done

if (( ${#problems[@]} > 0 )); then
  echo "一部の片付けができませんでした:" >&2
  printf -- '- %s\n' "${problems[@]}" >&2
  exit 1
fi
echo "PR #$pr の後片付けが終わりました。"
