#!/usr/bin/env bash
# iOS 向けにビルドする（先に Unity のエディタを閉じる）。書き出す間は Unity の画面が開き、終わると自動で閉じる。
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

. scripts/unity-common.sh

folder="$PWD/Builds/iOS-$1"
log="$PWD/Logs/build-ios-$1.log"

mkdir -p Logs
echo "Unity から Xcode プロジェクトを書き出しています（初回は 10 分ほどかかることがあります）..."
if ! run_unity "$log" -buildTarget iOS -executeMethod "Heyaria.Editor.IosBuild.$method"; then
  echo "失敗: 書き出せませんでした（詳細: ${log}）"
  grep -E 'BuildFailedException' "$log" | sort -u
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
