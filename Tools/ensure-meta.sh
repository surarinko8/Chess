#!/usr/bin/env bash
# Assets/Scripts 配下で .meta が無いファイル・フォルダに .meta を作る。
#   Tools/ensure-meta.sh          作成する
#   Tools/ensure-meta.sh --check  作成せず、抜けがあれば一覧を出して終了コード 1
# Unity を開かずにスクリプトを追加したときに使う。Unity が作る .meta と同じ書式にしている。
set -euo pipefail
cd "$(dirname "$0")/.."

check=false
[[ "${1:-}" == "--check" ]] && check=true

new_guid() { od -An -N16 -tx1 /dev/urandom | tr -d ' \n'; }

write_meta() {
  local target="$1" guid
  guid="$(new_guid)"
  if [[ -d "$target" ]]; then
    printf 'fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' "$guid"
  else
    case "$target" in
      *.cs)
        printf 'fileFormatVersion: 2\nguid: %s\nMonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' "$guid" ;;
      *.asmdef)
        printf 'fileFormatVersion: 2\nguid: %s\nAssemblyDefinitionImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' "$guid" ;;
      *)
        printf 'fileFormatVersion: 2\nguid: %s\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' "$guid" ;;
    esac
  fi > "$target.meta"
}

missing=0
while IFS= read -r -d '' path; do
  [[ "$path" == *.meta ]] && continue
  if [[ ! -e "$path.meta" ]]; then
    missing=$((missing + 1))
    if $check; then
      echo "missing .meta: $path"
    else
      write_meta "$path"
      echo "created: $path.meta"
    fi
  fi
done < <(find Assets/Scripts -mindepth 0 -print0)

# 対応するファイルが無い .meta (削除・移動の取り残し) も検出する
while IFS= read -r -d '' meta; do
  if [[ ! -e "${meta%.meta}" ]]; then
    missing=$((missing + 1))
    echo "orphan .meta: $meta"
  fi
done < <(find Assets/Scripts -name '*.meta' -print0)

if $check && (( missing > 0 )); then
  echo "Tools/ensure-meta.sh を実行して .meta を作成するか、取り残された .meta を削除してください。" >&2
  exit 1
fi
