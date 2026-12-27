#!/usr/bin/env bash
# iOS 向けにビルドする（先に Unity のエディタを閉じる）。
# 使い方:
#   ./scripts/build-ios.sh simulator   シミュレータ用の .app まで作る
#   ./scripts/build-ios.sh device      実機用の Xcode プロジェクトを書き出す（署名は Xcode で選ぶ）

set -uo pipefail
cd "$(git rev-parse --show-toplevel)" || exit 1

case "${1:-}" in
  simulator) method=ExportForSimulator ;;
  device) method=ExportForDevice ;;
  *)
    echo "使い方: ./scripts/build-ios.sh simulator または device"
    exit 64
    ;;
esac

version=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)
unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
folder="$PWD/Builds/iOS-$1"
log="$PWD/Logs/build-ios-$1.log"

if [ ! -x "$unity" ]; then
  echo "Unity $version が見つかりません。Unity Hub で入れてください。"
  exit 1
fi

mkdir -p Logs
echo "Unity から Xcode プロジェクトを書き出しています（初回は 10 分ほどかかることがあります）..."
if ! "$unity" -batchmode -quit -projectPath "$PWD" -buildTarget iOS \
  -executeMethod "Heyaria.Editor.IosBuild.$method" -logFile "$log" >/dev/null 2>&1; then
  echo "失敗: 書き出せませんでした。Unity のエディタが開いていないか、$log を確かめてください。"
  grep -E 'error CS[0-9]+|BuildFailedException' "$log" | sort -u
  exit 1
fi

if [ "$1" = device ]; then
  echo "書き出しました: ${folder}/Unity-iPhone.xcodeproj"
  exit 0
fi

xcode_log="$PWD/Logs/xcodebuild-simulator.log"
echo "シミュレータ用にビルドしています..."
if ! xcodebuild -project "$folder/Unity-iPhone.xcodeproj" -scheme Unity-iPhone -configuration Release \
  -destination 'generic/platform=iOS Simulator' -derivedDataPath "$folder/DerivedData" \
  CODE_SIGNING_ALLOWED=NO build >"$xcode_log" 2>&1; then
  echo "失敗: ビルドできませんでした（詳細: ${xcode_log}）"
  grep -E 'error:' "$xcode_log" | sort -u | head -20
  exit 1
fi
echo "できました: $(find "$folder/DerivedData/Build/Products" -maxdepth 2 -name '*.app' | head -1)"
