#!/bin/zsh
# Rebuilds every model from the scripts in this folder. Usage: ArtSource/build.sh [name-filter]
cd "$(dirname "$0")/blender"
B=${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}
L=$(mktemp -d)
if [[ -z "$1" || "$1" == creatures ]]; then for c in Melee Gunner Boss; do $B -b --factory-startup -P build_creatures.py -- $c > $L/$c.log 2>&1 & done; fi
[[ "$1" == creatures ]] || for i in 0 1 2 3 4 5; do $B -b --factory-startup -P build_kit.py -- $i/6 "$1" > $L/$i.log 2>&1 & done; wait
grep -hE "KITFAIL|Error|^CREATURE" $L/*.log; echo "$(grep -ho "': [0-9]*" $L/*.log | wc -l | tr -d ' ') models built"
