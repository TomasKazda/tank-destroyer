#!/usr/bin/env bash
# Natočí záběry traileru v otevřeném editoru do Recordings. Použití: AgentScripts/trailer.sh <záběr> [<záběr>...]
cd "$(dirname "$0")/.." || exit 2
mkdir -p Recordings
unity command editor.playmode stop --no-banner >/dev/null 2>&1
out=$(unity recompile --no-banner --non-interactive 2>&1) || { echo "$out" | grep -E "^error|Error" | sort -u | head -25; echo "COMPILE FAILED"; exit 1; }
failed=0
for id in "$@"; do
    rm -f Temp/trailer.txt "Recordings/$id.mp4"
    echo "$id" > Temp/trailer-request.txt
    unity command editor.playmode start --no-banner >/dev/null 2>&1
    unity command editor set_auto_tick --no-banner >/dev/null 2>&1
    for i in $(seq 1 20); do
        start=$(unity command script run --file AgentScripts/ShootTrailer.cs --entry ShootTrailer.Run --no-banner --format json 2>&1)
        echo "$start" | grep -q started && break
        sleep .5
    done
    if ! echo "$start" | grep -q started; then echo "$id: NOT STARTED $(echo "$start" | head -c 600)"; failed=1; continue; fi
    for i in $(seq 1 $((${WAIT:-60} * 2))); do [ -f Temp/trailer.txt ] && break; sleep .5; done
    if [ -f Temp/trailer.txt ]; then echo "$id: $(head -c 900 Temp/trailer.txt)"; else echo "$id: NO RESULT $(echo "$start" | head -c 600)"; fi
    grep -q '^OK' Temp/trailer.txt 2>/dev/null || failed=1
    unity command editor.playmode stop --no-banner >/dev/null 2>&1
done
exit $failed
