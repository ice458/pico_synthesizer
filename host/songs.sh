#!/bin/bash
# Render every .mid in a folder in parallel:  songs.sh in_dir out_dir [render|render-asan] [options]
cd "$(dirname "$0")"; in=$1; out=$2; bin=${3:-render}; shift 3
mkdir -p "$out"
ls "$in"/*.mid | nice xargs -P 6 -I{} sh -c 'b=$(basename "{}" .mid); echo "$b: $(./'$bin' "{}" "'$out'/$b.wav" '"$*"' 2>&1 | tail -1)"'
