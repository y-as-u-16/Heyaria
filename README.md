# Heyaria

日本の間取りの部屋を、好きな家具と色で飾るゲームです。家具を運び入れる短いパズルがおまけで付きます。

> 試作中です。まだ遊べません。

- エンジン: Unity（URP）
- 対象: iPhone

## 開発の決まり

- 配置と搬入のルールは、Unity に依存しない C# で書いて単体テストを付ける
- 家・家具・お題は JSON のデータで持つ
- Asset Store の素材は再配布できないため `Assets/AssetStore/` に入れ、コミットしない
- コミットの前に `./scripts/check-no-secrets.sh` を実行する

## ライセンス

コードは [MIT](LICENSE) です。
