#!/usr/bin/env bash
# Unity の画面を開いて EditMode テストを実行し、本数と成否を表示する。終わると Unity は自動で閉じる。
# 使い方: ./scripts/test-unity.sh（先に Unity のエディタを閉じる）

set -uo pipefail
cd "$(git rev-parse --show-toplevel)" || exit 1
. scripts/unity-common.sh

results="$PWD/Logs/editmode.xml"
log="$PWD/Logs/editmode.log"

mkdir -p Logs
rm -f "$results"

echo "Unity $version でテストを実行しています（初回は数分かかります）..."
run_unity "$log" -runTests -testPlatform EditMode -testResults "$results"
status=$?

if [ ! -f "$results" ]; then
  echo "失敗: テストを実行できませんでした。${log} にエラーが無いかを確かめてください。"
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
