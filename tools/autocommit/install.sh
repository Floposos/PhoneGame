#!/bin/bash
# Einmal ausfuehren: legt den Branch "claude" an und richtet den Hintergrunddienst ein.
set -e
cd "$(dirname "$0")/../.."
REPO="$(pwd)"
LABEL=de.itwerkstatt.autocommit
PLIST="$HOME/Library/LaunchAgents/$LABEL.plist"
git push -u origin main
git switch claude 2>/dev/null || git switch -c claude
git push -u origin claude
touch tools/autocommit/commit.txt
mkdir -p "$HOME/Library/LaunchAgents"
cat > "$PLIST" <<PL
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>Label</key><string>$LABEL</string>
  <key>ProgramArguments</key><array><string>/bin/bash</string><string>$REPO/tools/autocommit/autocommit.sh</string></array>
  <key>WatchPaths</key><array><string>$REPO/tools/autocommit/commit.txt</string></array>
</dict></plist>
PL
launchctl bootout "gui/$(id -u)/$LABEL" 2>/dev/null || true
launchctl bootstrap "gui/$(id -u)" "$PLIST"
sleep 2
echo "Automatischer Commit eingerichtet" > tools/autocommit/commit.txt
sleep 15
cat tools/autocommit/log.txt
