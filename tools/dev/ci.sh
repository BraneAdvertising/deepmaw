#!/bin/sh
# commit with the lane's identity and footer, push. sh tools/dev/ci.sh "message"
for f in $(git diff --name-only HEAD -- 'js/*.js'; git ls-files -o --exclude-standard 'js/*.js'); do [ -f "$f" ] && { node --input-type=module --check < "$f" || exit 1; }; done
git add -A && git -c user.name="DEEPMAW" -c user.email="noreply@anthropic.com" commit -q -m "$1

Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_011f7t7QEo9LhESXWacVTVGU" && git push -q origin h33/city && git log --oneline | head -1
