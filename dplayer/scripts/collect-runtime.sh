#!/usr/bin/env bash
set -euo pipefail
[[ ${MSYSTEM:-} == UCRT64 ]] || exit 1
dest="$1"
mkdir -p "$dest" "$dest/licenses/msys2"
declare -A seen=() packages=()
queue=(libmpv-2.dll)
while ((${#queue[@]})); do
  dll=${queue[0]}; queue=("${queue[@]:1}")
  key=${dll,,}; [[ -z ${seen[$key]+x} ]] || continue
  seen[$key]=1
  src=$(find /ucrt64/bin -maxdepth 1 -iname "$dll" -print -quit)
  [[ -n "$src" ]] || continue
  cp "$src" "$dest/"
  package=$(pacman -Qoq "$src"); packages[$package]=1
  while IFS= read -r dep; do [[ -z "$dep" ]] || queue+=("$dep"); done < <(objdump -p "$src" | awk '/DLL Name:/ {print $3}')
done
[[ -f "$dest/libmpv-2.dll" ]]
for package in "${!packages[@]}"; do
  pacman -Q "$package"
  while IFS= read -r license; do
    [[ -f "$license" ]] || continue
    mkdir -p "$dest/licenses/msys2/$package"
    cp "$license" "$dest/licenses/msys2/$package/$(basename "$license")"
  done < <(pacman -Qlq "$package" | grep '/share/licenses/' || true)
done | sort > "$dest/runtime-packages.txt"

# Record the exact installed package bases and versions for source review.
for package in "${!packages[@]}"; do
  version=$(pacman -Q "$package" | cut -d" " -f2)
  desc="/var/lib/pacman/local/$package-$version/desc"
  base=$(awk '$0=="%BASE%"{getline;print;exit}' "$desc")
  [[ -n "$base" ]] || base="$package"
  printf "%s\t%s\t%s\t%s\n" "$package" "$version" "$base" "https://repo.msys2.org/mingw/sources/$base-${version#*:}.src.tar.zst"
done | sort > "$dest/runtime-source-inventory.tsv"
