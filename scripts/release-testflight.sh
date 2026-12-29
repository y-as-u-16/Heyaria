#!/usr/bin/env bash
# 書き出し・署名・ビルド・TestFlight へのアップロードをまとめて行う（先に Unity のエディタを閉じる）。
# 使い方: ./scripts/release-testflight.sh（途中で 1Password の承認を求められる）

set -uo pipefail
cd "$(git rev-parse --show-toplevel)" || exit 1

./scripts/check-release-ready.sh || exit 1

if [ ! -f .env.fastlane ]; then
  echo "失敗: .env.fastlane がありません。README の「TestFlight への配信」を見て作ってください。"
  exit 1
fi

# 文字コードが決まっていないと、fastlane が日本語で落ちる
export LC_ALL=en_US.UTF-8
# --env fastlane は付けない。付けると、op が入れた値を fastlane が op:// の文字列で上書きする
op run --env-file=.env.fastlane -- bundle exec fastlane beta
