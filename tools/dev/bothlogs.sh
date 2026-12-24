#!/bin/bash
# after a merge that stopped only at docs/AI_LOG.md: keeps the entries of both sides and finishes the merge
cd "$(dirname "$0")/../.."; [ "$(git ls-files -u | cut -f2 | sort -u)" = docs/AI_LOG.md ] || { echo "other conflicts:"; git ls-files -u | cut -f2 | sort -u; exit 1; }
sed -i -E '/^(<<<<<<< .*|=======|>>>>>>> .*)$/d' docs/AI_LOG.md; git add docs/AI_LOG.md; git -c user.name="DEEPMAW" -c user.email="noreply@anthropic.com" commit -q --no-edit; git log --oneline -1
