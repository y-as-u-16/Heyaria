#!/usr/bin/env bash
# 公開リポジトリにコミットしてはいけないものを検出する。
# 使い方: ./scripts/check-no-secrets.sh

set -uo pipefail
cd "$(git rev-parse --show-toplevel)" || exit 1

violations=0
SELF=':!scripts/check-no-secrets.sh'

fail() {
  echo "::error file=$1::$2"
  violations=$((violations + 1))
}

check_content() {
  local pattern=$1 message=$2
  shift 2
  local file status
  # 一致した行を出すと CI の公開ログに値が残るため、ファイル名だけを出す
  while IFS= read -r file; do
    [ -n "$file" ] && fail "$file" "$message"
  done < <(git grep -lIE -e "$pattern" -- "$@")
  git grep -qIE -e "$pattern" -- "$@"
  status=$?
  if [ "$status" -gt 1 ]; then
    fail "scripts/check-no-secrets.sh" "検査そのものが失敗しました: $message"
  fi
}

check_content 'BEGIN [A-Z ]*PRIVATE KEY|gh[pousr]_[A-Za-z0-9]{36}|github_pat_[A-Za-z0-9_]{50,}|xox[baprs]-[A-Za-z0-9-]+|AKIA[0-9A-Z]{16}' \
  '認証情報らしき文字列が含まれています' . "$SELF"

check_content '/Users/[A-Za-z0-9._-]+/' \
  '手元のパス（ユーザー名）が含まれています' . "$SELF"

# Unity と Xcode は署名の設定をプロジェクトファイルへ自動で書き込む
check_content '^ *(appleDeveloperTeamID|cloudProjectId|organizationId|AndroidKeystoreName): *[^ ]' \
  '署名または Unity アカウントの識別子は空に保ってください' 'ProjectSettings/ProjectSettings.asset'

check_content '(team_id|apple_id|username|key_id|issuer_id|git_url)[(: ]+["'\''][^"'\'']' \
  'fastlane に識別子を直接書かず、環境変数から読んでください' 'fastlane'

while IFS= read -r file; do
  [ -n "$file" ] && fail "$file" '鍵・証明書・環境変数・Asset Store の素材はコミットできません'
done < <(git ls-files -- '*.p8' '*.p12' '*.pem' '*.key' '*.cer' '*.mobileprovision' '*.keystore' '*.jks' \
  '.env*' '**/.env*' 'secrets/**' '**/secrets/**' '*GoogleService-Info*.plist' '*google-services*.json' \
  'Assets/AssetStore/**' '*.unitypackage')

if [ "$violations" -gt 0 ]; then
  echo "機密情報チェックに失敗しました: 違反 $violations 件"
  exit 1
fi

echo "機密情報チェックに合格しました。"
