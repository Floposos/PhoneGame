#!/bin/bash
# Committet und pusht auf den Branch "claude", sobald tools/autocommit/commit.txt geschrieben wird.
export PATH="/opt/homebrew/bin:/usr/local/bin:/usr/bin:/bin"
export GIT_TERMINAL_PROMPT=0
cd "$(dirname "$0")/../.." || exit 1
LOG=tools/autocommit/log.txt
exec >>"$LOG" 2>&1
echo "--- $(date)"
MSG=tools/autocommit/commit.txt
[ -s "$MSG" ] || { echo "Keine Commit-Nachricht"; exit 0; }
BRANCH="$(git branch --show-current)"
[ "$BRANCH" = "claude" ] || { echo "Nicht auf Branch claude (sondern $BRANCH), nichts getan"; exit 0; }
git add -A
git diff --cached --quiet || git commit -F "$MSG" || exit 1
git push origin claude || exit 1
if command -v gh >/dev/null; then
  [ "$(gh pr view claude --json state -q .state 2>/dev/null)" = "OPEN" ] || gh pr create --base main --head claude --title "Stand von Claude" --body "Automatisch erstellt. Bitte mit 'Create a merge commit' mergen."
fi
echo "OK"
