#!/bin/bash
# Usage: run_scenario.sh <Scenario>  — fresh play mode, run, wait for the end, print the log.
cd G:/GameProject/Prescript/PrescriptGame
SP="${PRESCRIPT_LOGS:-$(dirname "$0")/logs}"; mkdir -p "$SP"
unity command editor.playmode stop --project-path . >/dev/null 2>&1

unity command console clear --project-path . >/dev/null 2>&1
unity command editor.playmode start --project-path . >/dev/null 2>&1
unity command editor set_auto_tick --project-path . -- --enabled true >/dev/null 2>&1
unity command editor.playmode set_run_in_background --project-path . -- --enabled true >/dev/null 2>&1
unity command script eval --project-path . -- --code "return Prescript.EditorTools.Playtest.Start(\"$1\");" 2>&1 | tail -1
unity command job wait --project-path . --timeout 450 -- --condition '{"member":"State","find-type":"Prescript.NightRun","op":"equals","value":"Ended"}' --timeout 440 2>&1 | grep -E "^met|error" | head -2
unity command console get --project-path . -- --tail 800 > "$SP/$1.json" 2>&1
python -c "
import json,sys
d=open(sys.argv[1],encoding='utf-8').read()
arr=json.loads(d[d.index('['):d.rindex(']')+1])
for e in arr:
  m=e['message']
  if ('Playtest' in m or 'Prescript]' in m or e['level'] in ('error','exception')):
    print(e['timestampUtc'][11:19], e['level'][:4], m[:200].replace('\n',' | '))
" "$SP/$1.json"
