#!/bin/bash
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root" || exit 1
fail=0
skipped() {
  local part
  local IFS=/
  for part in $1; do
    case "$part" in
      .*|*~) return 0 ;;
    esac
  done
  return 1
}
guids=$(mktemp)
trap 'rm -f "$guids"' EXIT
while IFS= read -r path; do
  rel="${path#./}"
  [ "$rel" = "." ] && continue
  skipped "$rel" && continue
  case "$rel" in
    *.meta)
      target="${rel%.meta}"
      if [ ! -e "$target" ]; then
        echo "orphan meta: $rel"
        fail=1
      fi
      guid=$(sed -n 's/^guid: *//p' "$rel" | head -n 1 | tr -d '\r')
      if [ -z "$guid" ]; then
        echo "meta without guid: $rel"
        fail=1
      else
        printf '%s\t%s\n' "$guid" "$rel" >> "$guids"
      fi
      ;;
    *)
      if [ ! -e "$rel.meta" ]; then
        echo "missing meta: $rel"
        fail=1
      fi
      ;;
  esac
done < <(find . -mindepth 1 \( -name .git -o -name '.*' -o -name '*~' \) -prune -o -print)
dups=$(awk -F'\t' '{c[$1]++; f[$1]=(f[$1] == "" ? $2 : f[$1] ", " $2)} END {for (g in c) if (c[g] > 1) print g ": " f[g]}' "$guids")
if [ -n "$dups" ]; then
  while IFS= read -r line; do
    echo "duplicate guid $line"
  done <<< "$dups"
  fail=1
fi
exit $fail
