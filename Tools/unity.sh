#!/usr/bin/env bash
# Batchmode helpers. Usage: Tools/unity.sh compile | setup | player | build | test
set -u
UNITY="${UNITY:-$HOME/Unity/Hub/Editor/6000.3.23f1/Editor/Unity}"
cd "$(dirname "$0")/.."
mkdir -p Logs TestResults
case "${1:-compile}" in
  compile) "$UNITY" -batchmode -nographics -quit -projectPath . -logFile Logs/compile.log; LOG=Logs/compile.log ;;
  setup)   "$UNITY" -batchmode -nographics -quit -projectPath . -executeMethod DharohAR.EditorTools.ProjectSetup.RunAll -logFile Logs/setup.log; LOG=Logs/setup.log ;;
  player)  "$UNITY" -batchmode -nographics -quit -projectPath . -executeMethod DharohAR.EditorTools.PlayerCompileCheck.Run -logFile Logs/player.log; LOG=Logs/player.log ;;
  build)   "$UNITY" -batchmode -nographics -quit -projectPath . -executeMethod DharohAR.EditorTools.BuildCheck.Run -logFile Logs/build.log; LOG=Logs/build.log ;;
  test)    rm -f TestResults/editmode.xml; "$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults/editmode.xml -logFile Logs/tests.log; LOG=Logs/tests.log ;;
esac
CODE=$?
echo "unity exit=$CODE"
grep -E "error CS|\[Setup\]|Exception|executeMethod" "$LOG" | grep -v "^\s*$" | sort -u | head -40
if [ "${1:-}" = test ] && [ -f TestResults/editmode.xml ]; then
  grep -o '<test-run [^>]*' TestResults/editmode.xml | grep -oE '(total|passed|failed|skipped)="[0-9]+"' | tr '\n' ' '; echo
  grep -B1 -A6 'result="Failed"' TestResults/editmode.xml | grep -E 'test-case|message|CDATA' | head -40
fi
if grep -q "error CS" "$LOG"; then echo "COMPILE ERRORS"; exit 1; fi
exit $CODE
