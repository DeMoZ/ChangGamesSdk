#!/bin/bash
set -euo pipefail

if [ $# -ne 1 ]; then
  echo "Usage: $0 <vectors-tag>" >&2
  exit 1
fi

tag="$1"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
dest="$root/Tests/Editor/LearningVectors"
mkdir -p "$dest"

create_folder_meta() {
  local meta="$1.meta"
  if [ ! -f "$meta" ]; then
    local guid
    guid="$(uuidgen | tr -d - | tr A-Z a-z)"
    cat <<EOF > "$meta"
fileFormatVersion: 2
guid: $guid
folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
EOF
  fi
}

create_text_meta() {
  local meta="$1.meta"
  if [ ! -f "$meta" ]; then
    local guid
    guid="$(uuidgen | tr -d - | tr A-Z a-z)"
    cat <<EOF > "$meta"
fileFormatVersion: 2
guid: $guid
TextScriptImporter:
  externalObjects: {}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
EOF
  fi
}

create_folder_meta "$dest"

files=(
  "mark-update.json"
  "log-append.json"
  "sentence-hidden-words.json"
  "sentence-check.json"
)

for name in "${files[@]}"; do
  gh api "repos/DeMoZ/KruChaangPlatform/contents/vectors/$name?ref=$tag" --jq .content | base64 -d > "$dest/$name"
  create_text_meta "$dest/$name"
done

printf '%s\n' "$tag" > "$dest/VERSION.txt"
create_text_meta "$dest/VERSION.txt"
