# test-unity.sh と build-ios.sh から読み込む共通部分。単体では実行しない。
# Unity は必ず画面を出して動かす（画面なしの自動処理は Personal のライセンスで使えない。Issue #8）。

version=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)
unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
unity_time_limit=${UNITY_TIME_LIMIT:-3600}

if [ ! -x "$unity" ]; then
  echo "Unity $version が見つかりません。Unity Hub で入れてください。"
  exit 1
fi

# ダイアログを出している Unity は、普通の終了の合図では閉じないことがある
stop_unity() {
  kill "$1"
  for _ in $(seq 1 15); do
    kill -0 "$1" 2>/dev/null || return 0
    sleep 2
  done
  kill -9 "$1"
}

# 使い方: run_unity <ログ> <Unity に渡す引数...>
# 画面ありの Unity は、失敗してもダイアログを出して待ち続けることがあるため、ログを見て止める
run_unity() {
  local log=$1 pid seconds=0
  shift
  if pgrep -f -- "-projectpath $PWD( |\$)" >/dev/null || pgrep -f -- "-projectPath $PWD( |\$)" >/dev/null; then
    echo "失敗: このプロジェクトを開いている Unity があります。閉じてからやり直してください。"
    return 1
  fi

  rm -f "$log"
  "$unity" -projectPath "$PWD" -logFile "$log" "$@" >/dev/null 2>&1 &
  pid=$!
  trap 'kill "$pid" 2>/dev/null; exit 130' INT TERM
  while kill -0 "$pid" 2>/dev/null; do
    if grep -qE 'error CS[0-9]+' "$log" 2>/dev/null; then
      echo "失敗: C# のコンパイルエラーがあります。"
      grep -E 'error CS[0-9]+' "$log" | sort -u
      stop_unity "$pid"
      break
    fi
    if [ "$seconds" -ge "$unity_time_limit" ]; then
      echo "失敗: ${unity_time_limit} 秒たっても終わらないため、Unity を止めました。"
      stop_unity "$pid"
      break
    fi
    sleep 2
    seconds=$((seconds + 2))
  done
  wait "$pid"
  local status=$?
  trap - INT TERM
  return "$status"
}
