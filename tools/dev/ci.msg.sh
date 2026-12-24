#!/bin/bash
# commit and push this lane's work: tools/dev/ci.msg.sh "title" "body"
cd "$(dirname "$0")/../.."; git add -A js tools docs godot; git -c user.name="DEEPMAW" -c user.email="noreply@anthropic.com" commit -q -m "$1" -m "$2" -m "Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_011f7t7NJDTdiYif4GSyqxkF"; git push -q origin HEAD:h33/anim; git log --oneline -1
