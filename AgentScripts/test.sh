#!/usr/bin/env bash
# Přeloží projekt v otevřeném editoru a spustí testy, víc filtrů najednou v jednom běhu.
# Použití: AgentScripts/test.sh editor|playmode [Filtr] [Filtr...]
cd "$(dirname "$0")/.." || exit 2
mode=$1; shift
unity command editor.playmode stop --no-banner >/dev/null 2>&1 # testy začínají vždy v klidovém editoru
out=$(unity recompile --no-banner --non-interactive 2>&1) || { echo "$out" | grep -E "^error|Error" | sort -u | head -${MAX:-25}; echo "COMPILE FAILED"; exit 1; }
rm -f Temp/test-results.txt
(IFS='|'; echo "$mode;$*") > Temp/test-request.txt
[ "$mode" = playmode ] && unity command editor set_auto_tick --no-banner >/dev/null 2>&1
start=$(unity command script run --file AgentScripts/RunTests.cs --entry RunTests.Run --no-banner --format json 2>&1)
echo "$start" | grep -q started || { echo "$start" | head -c 600; exit 1; }
for i in $(seq 1 $((${WAIT:-270} * 2))); do [ -f Temp/test-results.txt ] && break; sleep .5; done
[ -f Temp/test-results.txt ] || { echo "NO RESULT"; exit 1; }
head -c ${CHARS:-6000} Temp/test-results.txt
last=$(tail -1 Temp/test-results.txt)
echo "$last" | grep -qE '^([1-9][0-9]*)/\1 passed' && ! grep -q '^FAIL' Temp/test-results.txt
