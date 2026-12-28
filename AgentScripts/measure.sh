#!/usr/bin/env bash
# Automatická posádka odehraje mise a vypíše výsledky. Použití: AgentScripts/measure.sh "Mise;počet" ["Mise;počet"...]
cd "$(dirname "$0")/.." || exit 2
printf '%s\n' "$@" > Temp/measure.txt
WAIT=${WAIT:-280} AgentScripts/test.sh playmode MissionPlaythrough | grep -E "FAIL|passed|error|COMPILE|^ +at" | cut -c1-300
cat Temp/missions.txt
