#!/usr/bin/env bash
# ユーザーのレビュー (見た目・エディタでの動作確認) 用の作業フォルダに、PR か main を取り出す。
#
#   Tools/review-checkout.sh <PR番号|main>
#
# 確認用フォルダは固定で、メインの作業ツリーから見て ../worktrees/review。
# 環境変数 REVIEW_DIR で変えられる (テスト用。最後のフォルダ名は review でなければならない)。
#
# 前提: この確認用フォルダはレビュー専用で、捨ててよいものだけが入る。
#   Unity が前回の確認で書き換えた・作ったファイル (ProjectSettings など) は、取り出す前に捨てる。
#   Library などの .gitignore 済みのものは残す (開き直しを速くするため)。
#
# 取り出す前の安全確認 (どれかが満たされなければ、何も変えずに終了コード 1):
#   - 対象が git worktree list に載っていて、メインの作業ツリーではない
#   - 対象の最後のフォルダ名が review
#   - Temp/UnityLockfile がない (Unity で開いていない)
# Lockfile の確認はフォルダがあるときだけ行う。Unity がクラッシュして残った Lockfile も区別できないので、
# 手で消すまで止め続ける (Unity が動いていないことを確かめてから Temp/UnityLockfile を削除する)。
# フォルダがなければ git worktree add --detach で作る (ブランチは作らない)。
set -euo pipefail

arg="${1:?PR 番号か main を指定してください}"
if [[ "$arg" != main && ! "$arg" =~ ^[0-9]+$ ]]; then
  echo "PR 番号か main を指定してください: $arg" >&2; exit 2
fi

# 実行場所が別の worktree でも同じ確認用フォルダになるよう、先頭 (メイン) の作業ツリーを基準にする
main_wt="$(git -C "$(dirname "$0")" worktree list --porcelain | sed -n '1s/^worktree //p')"
[[ -n "$main_wt" ]] || { echo "メインの作業ツリーを特定できません" >&2; exit 1; }
target="${REVIEW_DIR:-$main_wt/../worktrees/review}"

# 相対パスや .. を含んでも比較できるよう、存在する親フォルダを解決して絶対パスにする
# MSYS の /tmp などの別名と git が出す C:/ 形式がずれるので、pwd -W (Windows 形式) があればそれに揃える
canon() { (cd "$1" && { pwd -W 2>/dev/null || pwd; }); }
# 親フォルダがまだ無いとき (初回) は解決できないので、そのまま使う。ここではフォルダを作らない
abs() { local d; d="$(dirname "$1")"; if [[ -d "$d" ]]; then echo "$(canon "$d")/$(basename "$1")"; else echo "$1"; fi; }

# 名前の確認を先に行い、違うときはフォルダも作らない
[[ "$(basename "$target")" == review ]] || { echo "確認用フォルダの名前が review ではありません: $target" >&2; exit 1; }
target="$(abs "$target")"
main_abs="$(canon "$main_wt")"
[[ "$target" != "$main_abs" ]] || { echo "メインの作業ツリーは対象にできません: $target" >&2; exit 1; }

# ---- 安全確認 (取り出す前。fetch もしない)
# 登録されている worktree のパスを 1 行ずつ出す。日本語などが引用符と 8 進エスケープにならないよう -z で取る
list_worktrees() { git -C "$main_wt" worktree list --porcelain -z | tr '\000' '\n' | sed -n 's/^worktree //p'; }

# target が git worktree list に載っているか
is_listed() {
  local p
  while read -r p; do
    [[ -n "$p" && "$(canon "$p" 2>/dev/null)" == "$target" ]] && return 0
  done < <(list_worktrees)
  return 1
}

if [[ ! -e "$target" ]]; then
  # 登録だけ残って実体が無い (フォルダを手で消した) ときは、自動では片付けず案内する
  # 部分一致だと review が review-24 に当たるので、1 行ずつ完全一致で比べる
  if list_worktrees | grep -qixF -- "$target"; then
    echo "worktree として登録されていますが、フォルダがありません。git worktree prune を実行してからもう一度実行してください: $target" >&2; exit 1
  fi
else
  is_listed || { echo "git worktree list にない場所です。何も変えません: $target" >&2; exit 1; }
  if [[ -e "$target/Temp/UnityLockfile" ]]; then
    echo "Unity で開いています。Unity を閉じてからもう一度実行してください: $target" >&2; exit 1
  fi
fi

# ---- 取り出すコミットを決める
if [[ "$arg" == main ]]; then
  git -C "$main_wt" fetch -q origin main
  ref=origin/main; title="main の最新"; label="main"
else
  git -C "$main_wt" fetch -q origin "pull/$arg/head"
  ref=FETCH_HEAD
  title="$(gh pr view "$arg" --json title -q .title 2>/dev/null || echo '(タイトル不明)')"; label="PR #$arg"
fi
commit="$(git -C "$main_wt" rev-parse "$ref^{commit}")"

# ---- 取り出す
if [[ ! -e "$target" ]]; then
  mkdir -p "$(dirname "$target")"
  git -C "$main_wt" worktree add -q --detach "$target" "$commit"
else
  # 安全確認が済んだ確認用フォルダの中だけで、変更を捨てる (-x は付けない: Library は残す)
  git -C "$target" checkout -q -f --detach "$commit"
  git -C "$target" clean -fdq
fi

win="$target"; command -v cygpath >/dev/null 2>&1 && win="$(cygpath -w "$target")"
echo "確認用フォルダ: $target"
echo "  (Windows: $win)"
echo "取り出したもの: $label $title"
echo "コミット: $(git -C "$target" log -1 --format='%h %s' "$commit")"
echo "Unity Hub で開く: 初回だけ「追加」→「ディスクから追加」で上のフォルダを選ぶ。2回目以降は一覧から開く。"
