#!/usr/bin/env bash
set -euo pipefail
inventory="$1"
dest="$2"
mkdir -p "$dest"
while IFS=$'\t' read -r name version base url; do
  [[ "$url" == https://repo.msys2.org/mingw/sources/* ]] || exit 1
  file="$dest/$(basename "$url")"
  [[ -s "$file" ]] && continue
  curl --fail --location --retry 3 --output "$file.partial" "$url"
  tar -tf "$file.partial" >/dev/null
  mv "$file.partial" "$file"
done < "$inventory"
cp "$inventory" "$dest/"
(cd "$dest"; sha256sum ./*.src.tar.zst > SOURCE-SHA256SUMS.txt)
# Review recipes, patches and any additional corresponding source before distribution.
