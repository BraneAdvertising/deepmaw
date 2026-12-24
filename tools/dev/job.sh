#!/bin/bash
# one job for an open tools/dev/sea.js page: tools/dev/job.sh TAG name 'javascript'   prints the answer; the picture is tools/dev/out/TAG_name.jpg
J=$(dirname "$0")/out/job_$1; for i in $(seq 300); do [ -f $J/ready ] && break; sleep 0.3; done; rm -f $J/$2.txt; printf '%s' "$3" > $J/$2.tmp; mv $J/$2.tmp $J/$2.js; for i in $(seq 360); do [ -f $J/$2.txt ] && { cat $J/$2.txt; echo; exit; }; sleep 0.3; done; echo timeout
