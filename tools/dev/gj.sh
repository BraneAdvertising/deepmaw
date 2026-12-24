#!/bin/bash
# a job for open gait.js pages: tools/dev/gj.sh "1 8 40" '{"ACT":"walk","TAG":"x"}'  (page <n> is started with: SERVE=<n> H_PORT=94<nn> node tools/dev/gait.js &; R is set to the page's number unless the job names one)
D="$(dirname "$0")/out"; for r in $1; do mkdir -p $D/gj_$r; rm -f $D/gj_$r/j.done; python3 -c "
import json,sys
o=json.loads(sys.argv[1])
if 'JSF' in o: o['JS']=open(o.pop('JSF')).read()
if 'R' not in o and not o.get('QUIT') and 'ACT' in o: o['R']=sys.argv[2]
if 'TAG' in o: o['TAG']+='_'+sys.argv[2]
open(sys.argv[3]+'.tmp','w').write(json.dumps(o))" "$2" $r $D/gj_$r/j; mv $D/gj_$r/j.tmp $D/gj_$r/j.json; done
for r in $1; do for i in $(seq ${W:-110}); do [ -f $D/gj_$r/j.done ] && break; sleep 1; done; cat $D/gj_$r/j.done 2>/dev/null || echo "page $r: still working"; done
