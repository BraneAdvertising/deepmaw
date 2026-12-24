#!/bin/sh
# commit and push on h33/story: sh tools/dev/ci_story.sh "message"
for f in $(git diff --name-only HEAD -- 'js/*.js'; git ls-files -o --exclude-standard 'js/*.js'); do [ -f "$f" ] && { node --input-type=module --check < "$f" || exit 1; }; done
[ "$(git branch --show-current)" = h33/story ] || exit 1
git add -A && git -c user.name="DEEPMAW" -c user.email="noreply@anthropic.com" commit -q -m "$1

Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_011f7t7QwLgbAGtDswW1gaCH" && git push -q origin h33/story && git log --oneline | head -1
