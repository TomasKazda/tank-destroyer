#!/usr/bin/env bash
# Přeloží projekt v otevřeném editoru a spustí testy.
# Použití: AgentScripts/test.sh editor|playmode [Filtr] [Filtr...]
cd "$(dirname "$0")/.." || exit 2
mode=$1; shift
out=$(unity recompile --no-banner --non-interactive 2>&1) || { echo "$out" | grep -E "error|warning|Error" | sort -u | head -${MAX:-25}; echo "COMPILE FAILED"; exit 1; }
[ $# -eq 0 ] && set -- ""
rc=0
for f in "$@"; do
  if [ "$mode" = editor ]; then
    res=$(unity command test run --mode editor --filter "$f" --no-banner --format json 2>/dev/null)
  else
    unity command editor set_auto_tick --no-banner >/dev/null 2>&1
    unity command test run --mode playmode --async-tests true --filter "$f" --no-banner --format json >/dev/null 2>&1
    for i in $(seq 1 ${WAIT:-280}); do
      sleep 1
      res=$(unity command test status --no-banner --format json 2>/dev/null)
      echo "$res" | grep -qE '"(status|state)":"(running|in_progress|queued|pending|starting)"' && continue
      echo "$res" | grep -qE '"fullName"|"total"' && break
    done
  fi
  echo "$res" | PYTHONUTF8=1 python AgentScripts/summarize_tests.py "${f:-vše}" || rc=1
done
exit $rc
