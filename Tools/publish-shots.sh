#!/usr/bin/env bash
# レビュー用のスクリーンショットを GitHub に上げ、PR に貼る Markdown を出力する。
#
#   Tools/publish-shots.sh <PR番号> <画像.png ...>
#
# 画像は作業ブランチの履歴に入れず、画像専用の review-assets ブランチ (main とは履歴を共有しない) の
# pr-<番号>/<日時>/ に置く。出力された Markdown を PR 本文の「スクリーンショット」に貼る。
set -euo pipefail
cd "$(dirname "$0")/.."

pr="${1:?PR 番号を指定してください}"
shift
(( $# > 0 )) || { echo "画像を1つ以上指定してください。" >&2; exit 2; }

repo="$(gh repo view --json nameWithOwner --jq .nameWithOwner)"
branch="review-assets"
stamp="$(date +%Y%m%d-%H%M%S)"
dest="pr-$pr/$stamp"

# 今の作業ツリーを汚さないよう、一時的な worktree で review-assets を扱う
worktree="$(mktemp -d)"
# 終わったら worktree と、初回に作られるローカルの review-assets ブランチを片付ける (リモートにだけ残す)
cleanup() {
  git worktree remove --force "$worktree" > /dev/null 2>&1 || true
  git branch -D "$branch" > /dev/null 2>&1 || true
}
trap cleanup EXIT

if git fetch -q origin "$branch" 2> /dev/null; then
  git worktree add -q --detach "$worktree" FETCH_HEAD
else
  # 初回: 履歴を持たない空のブランチを作る
  git worktree add -q --detach "$worktree"
  git -C "$worktree" checkout -q --orphan "$branch"
  git -C "$worktree" rm -rq --cached . > /dev/null
  git -C "$worktree" clean -fdxq
fi

mkdir -p "$worktree/$dest"
for file in "$@"; do
  cp "$file" "$worktree/$dest/"
done

git -C "$worktree" add "$dest"
git -C "$worktree" commit -q -m "[add]PR #$pr のレビュー用スクリーンショットを追加"
# GitHub が返す「PR を作りませんか」などのメッセージが Markdown に混ざらないよう、push の出力は捨てる
git -C "$worktree" push -q origin "HEAD:refs/heads/$branch" > /dev/null 2>&1

# PR に貼る Markdown。private リポジトリでも、閲覧権限のある人には GitHub 上で表示される
for file in "$@"; do
  name="$(basename "$file")"
  url="https://github.com/$repo/blob/$branch/$dest/$(node -e 'console.log(encodeURIComponent(process.argv[1]))' "$name")?raw=true"
  # PC のブラウザでは画像がそのまま表示される。スマホの GitHub アプリは private リポジトリの画像を
  # 本文に表示できない (「?」になる) ため、タップすればログイン状態で開けるリンクを見出しに付ける。(docs/decisions/0002)
  printf '**%s**（[画像を開く](%s)）\n\n![%s](%s)\n\n' "${name%.*}" "$url" "${name%.*}" "$url"
done
