#!/usr/bin/env bash
# Unity のバッチモードで EditMode テストを実行し、本数と成否を表示する。
# 使い方: ./scripts/test-unity.sh（先に Unity のエディタを閉じる）

set -uo pipefail
cd "$(git rev-parse --show-toplevel)" || exit 1

version=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)
unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
results="$PWD/Logs/editmode.xml"
log="$PWD/Logs/editmode.log"

if [ ! -x "$unity" ]; then
  echo "Unity $version が見つかりません。Unity Hub で入れてください。"
  exit 1
fi

mkdir -p Logs
rm -f "$results"

echo "Unity $version でテストを実行しています（初回は数分かかります）..."
"$unity" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults "$results" -logFile "$log" >/dev/null 2>&1
status=$?

if [ ! -f "$results" ]; then
  echo "失敗: テストを実行できませんでした。Unity のエディタが開いていないか、$log にエラーが無いかを確かめてください。"
  grep -E 'error CS[0-9]+' "$log" | sort -u
  exit 1
fi

count() {
  sed -n "s/.*<test-run [^>]* $1=\"\([0-9]*\)\".*/\1/p" "$results"
}
passed=$(count passed)
failed=$(count failed)
echo "成功 ${passed:-0} 本、失敗 ${failed:-0} 本（詳細: ${results}）"

# Unity はテストが 0 本でも終了コード 0 を返す
if [ "$status" -ne 0 ] || [ "${passed:-0}" -eq 0 ]; then
  echo "失敗: 落ちたテストがあるか、テストが 1 本も実行されていません。"
  exit 1
fi
