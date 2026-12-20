#!/usr/bin/env bash
# 盤を Blender で作り、駒 (原本の .blend) と一緒に FBX へ書き出す。
#
#   Tools/export-models.sh [--source chess.blend] [--out Assets/Models]
#
# - Blender: 環境変数 BLENDER で Blender の実行ファイルを指定できる。
# - 原本: 環境変数 CHESS_BLEND か --source。省略すると、リポジトリの親フォルダをたどって 素材置き場/chess.blend を探す。
#   原本は読み込むだけで書き換えない。
# - 書き出し後、新しいファイルの .meta は Unity が作る (docs/decisions/0009)。
# 処理本体は Tools/blender/export_chess_models.py。
set -euo pipefail
cd "$(dirname "$0")/.."

source="${CHESS_BLEND:-}"
out="Assets/Models"
while (( $# > 0 )); do
  case "$1" in
    --source) source="$2"; shift 2 ;;
    --out) out="$2"; shift 2 ;;
    *) sed -n '2,10p' "$0"; exit 2 ;;
  esac
done

if [[ -z "$source" ]]; then
  dir="$PWD"
  while [[ "$dir" != "/" && "$dir" != "." ]]; do
    if [[ -f "$dir/素材置き場/chess.blend" ]]; then source="$dir/素材置き場/chess.blend"; break; fi
    dir="$(dirname "$dir")"
  done
fi
if [[ -z "$source" || ! -f "$source" ]]; then
  echo "原本の chess.blend が見つかりません。CHESS_BLEND か --source で指定してください。" >&2
  exit 1
fi

blender="${BLENDER:-}"
if [[ -z "$blender" ]]; then
  blender="$(command -v blender || true)"
fi
if [[ -z "$blender" ]]; then
  # Windows の標準のインストール先 (新しい版を優先)
  blender="$(ls -d "/c/Program Files/Blender Foundation/Blender "*/blender.exe 2>/dev/null | sort -V | tail -n 1 || true)"
fi
if [[ -z "$blender" || ! -x "$blender" ]]; then
  echo "Blender が見つかりません。環境変数 BLENDER で blender の実行ファイルを指定してください。" >&2
  exit 1
fi

"$blender" -b --factory-startup --python-exit-code 1 --python Tools/blender/export_chess_models.py -- --source "$source" --out "$out"
