#!/usr/bin/env bash
# TestFlight に送ってよい状態（main の最新で、未コミットの変更が無い）かを確かめる。
# 使い方: ./scripts/check-release-ready.sh

set -uo pipefail
cd "$(git rev-parse --show-toplevel)" || exit 1

if ! git fetch --quiet origin main; then
  echo "失敗: GitHub から main の最新を取れませんでした。通信を確かめてください。"
  exit 1
fi

if [ "$(git rev-parse HEAD)" != "$(git rev-parse FETCH_HEAD)" ]; then
  echo "失敗: main の最新ではありません。git switch main と git pull のあとにやり直してください。"
  exit 1
fi

if ! changes=$(git status --porcelain); then
  echo "失敗: 変更の有無を確かめられませんでした。"
  exit 1
fi
if [ -n "$changes" ]; then
  echo "失敗: コミットしていない変更があります。"
  echo "$changes"
  exit 1
fi

echo "main の最新で、未コミットの変更はありません（$(git rev-parse --short HEAD)）。"
