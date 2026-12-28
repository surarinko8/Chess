#!/usr/bin/env bash
# ユーザーのレビュー (見た目・エディタでの動作確認) 用の作業フォルダに、PR か main を取り出す
#
#   Tools/review-checkout.sh <PR番号|main>
#
# PR 番号を渡すと、origin/main の最新に PR の head (pull/<番号>/head) をマージした状態を取り出す
#   結合した状態で確かめるため (GitHub の pull/<番号>/merge は使わず、手元でマージする)
#   マージのコミットは手元だけのもので、push しない ブランチも作らない
#   main とコンフリクトするときは、確認用フォルダを変えずに終了コード 1 で止まり、コンフリクトしたファイルを出す
# main を渡すと、origin/main の最新をそのまま取り出す
#
# 確認用フォルダは固定で、メインの作業ツリーから見て ../worktrees/review
# 環境変数 REVIEW_DIR で変えられる (テスト用、最後のフォルダ名は review でなければならない)
#
# 前提: この確認用フォルダはレビュー専用で、捨ててよいものだけが入る
#   Unity が前回の確認で書き換えた・作ったファイル (ProjectSettings など) は、取り出す前に捨てる
#   Library などの .gitignore 済みのものは残す (開き直しを速くするため)
#
# 取り出す前の安全確認 (どれかが満たされなければ、何も変えずに終了コード 1):
#   - 対象が git worktree list に載っていて、メインの作業ツリーではない
#   - 対象の最後のフォルダ名が review
# Unity で開いたまま (Temp/UnityLockfile がある) でも止めずに取り出す Unity に戻ると読み込み直す
# フォルダがなければ git worktree add --detach で作る (ブランチは作らない)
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
# 親フォルダがまだ無いとき (初回) は解決できないので、そのまま使う ここではフォルダを作らない
abs() { local d; d="$(dirname "$1")"; if [[ -d "$d" ]]; then echo "$(canon "$d")/$(basename "$1")"; else echo "$1"; fi; }

# 名前の確認を先に行い、違うときはフォルダも作らない
[[ "$(basename "$target")" == review ]] || { echo "確認用フォルダの名前が review ではありません: $target" >&2; exit 1; }
target="$(abs "$target")"
main_abs="$(canon "$main_wt")"
[[ "$target" != "$main_abs" ]] || { echo "メインの作業ツリーは対象にできません: $target" >&2; exit 1; }

# ---- 安全確認 (取り出す前で、fetch もしない)
# 登録されている worktree のパスを 1 行ずつ出す 日本語などが引用符と 8 進エスケープにならないよう -z で取る
list_worktrees() { git -C "$main_wt" worktree list --porcelain -z | tr '\000' '\n' | sed -n 's/^worktree //p'; }

# target が git worktree list に載っているか
is_listed() {
  local p
  while read -r p; do
    [[ -n "$p" && "$(canon "$p" 2>/dev/null)" == "$target" ]] && return 0
  done < <(list_worktrees)
  return 1
}

# Unity で開いているか 止めはせず、取り出したあとの案内に使う
unity_open=false
if [[ ! -e "$target" ]]; then
  # 登録だけ残って実体が無い (フォルダを手で消した) ときは、自動では片付けず案内する
  # 部分一致だと review が review-24 に当たるので、1 行ずつ完全一致で比べる
  if list_worktrees | grep -qixF -- "$target"; then
    echo "worktree として登録されていますが、フォルダがありません。git worktree prune を実行してからもう一度実行してください: $target" >&2; exit 1
  fi
else
  is_listed || { echo "git worktree list にない場所です。何も変えません: $target" >&2; exit 1; }
  [[ -e "$target/Temp/UnityLockfile" ]] && unity_open=true
fi

# ---- 取り出すコミットを決める (ここまでと、ここでは確認用フォルダを変えない)
short() { git -C "$main_wt" rev-parse --short "$1"; }

git -C "$main_wt" fetch -q origin main
main_commit="$(git -C "$main_wt" rev-parse "origin/main^{commit}")"
if [[ "$arg" == main ]]; then
  commit="$main_commit"
  what="main の最新 ($(short "$main_commit"))"
else
  git -C "$main_wt" fetch -q origin "pull/$arg/head"
  pr_commit="$(git -C "$main_wt" rev-parse "FETCH_HEAD^{commit}")"
  # 呼び出し元の場所ではなく、このリポジトリの origin から PR を探させる
  title="$(cd "$main_wt" && gh pr view "$arg" --json title -q .title 2>/dev/null || echo '(タイトル不明)')"
  what="main ($(short "$main_commit")) + PR #$arg ($(short "$pr_commit")) $title"

  # 作業ツリーと index を使わずにマージを試す (merge-tree --write-tree) どの作業ツリーも途中の状態にしない
  # 結果は 1 行目がマージ後の tree、コンフリクトがあれば 2 行目からそのファイル名 (--name-only)
  # 終了コードは 0 がきれいにマージできた、1 がコンフリクト、それ以外はマージできなかった (エラー)
  # 日本語のファイル名が 8 進エスケープにならないよう core.quotePath=false にする
  if merged="$(git -C "$main_wt" -c core.quotePath=false merge-tree --write-tree --name-only --no-messages "$main_commit" "$pr_commit")"; then
    :
  else
    rc=$?
    if [[ $rc -eq 1 ]]; then
      {
        echo "PR #$arg は main とコンフリクトしています。確認用フォルダは変えていません: $target"
        echo "コンフリクトしたファイル:"
        sed -n '2,$p' <<<"$merged" | sed 's/^/  /'
        echo "PR のブランチに main を取り込んでコンフリクトを解消してから、もう一度実行してください"
      } >&2
      exit 1
    fi
    echo "main と PR #$arg をマージできませんでした (git merge-tree の終了コード $rc)。確認用フォルダは変えていません" >&2
    exit 1
  fi
  tree="$(sed -n 1p <<<"$merged")"

  # 手元だけのマージのコミットを作る 親の順は main、PR (git merge と同じ)
  # ブランチを作らなくても、確認用フォルダの HEAD が指している間は gc で消えない
  # 作者は固定の名前にする: 手元だけのものと見分けられ、user.name が無い環境 (CI) でも失敗しない
  # 署名の設定 (commit.gpgSign) があっても、push しないコミットなので署名しない
  commit="$(GIT_AUTHOR_NAME=review-checkout GIT_AUTHOR_EMAIL=review-checkout@localhost \
    GIT_COMMITTER_NAME=review-checkout GIT_COMMITTER_EMAIL=review-checkout@localhost \
    git -C "$main_wt" commit-tree --no-gpg-sign "$tree" -p "$main_commit" -p "$pr_commit" \
    -m "レビュー用: main ($(short "$main_commit")) + PR #$arg ($(short "$pr_commit"))")"
fi

# ---- 取り出す
if [[ ! -e "$target" ]]; then
  mkdir -p "$(dirname "$target")"
  git -C "$main_wt" worktree add -q --detach "$target" "$commit"
else
  # 安全確認が済んだ確認用フォルダの中だけで、変更を捨てる (-x は付けない: Library と Temp は残す)
  # Unity で開いていても、Unity はファイルを開きっぱなしにしないので書き換えられる
  # ただし別のプログラムがファイルを開いていると途中で失敗するので、そのときは案内する
  if ! { git -C "$target" checkout -q -f --detach "$commit" && git -C "$target" clean -fdq; }; then
    echo "取り出しの途中で失敗しました。ファイルを開いているプログラム (Unity など) を閉じてから、もう一度実行してください: $target" >&2
    exit 1
  fi
fi

win="$target"; command -v cygpath >/dev/null 2>&1 && win="$(cygpath -w "$target")"
echo "確認用フォルダ: $target"
echo "  (Windows: $win)"
echo "取り出したもの: $what"
echo "コミット: $(git -C "$target" log -1 --format='%h %s' "$commit")"
if [[ "$unity_open" == true ]]; then
  echo "Unity で開いたまま取り出しました。Unity に戻ると、取り出したファイルを読み込み直します"
else
  echo "Unity Hub で開く: 初回だけ「追加」→「ディスクから追加」で上のフォルダを選ぶ。2回目以降は一覧から開く。"
fi
