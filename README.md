# Heyaria

日本の間取りの部屋を、好きな家具と色で飾るゲームです。家具を運び入れる短いパズルがおまけで付きます。

> 試作中です。まだ遊べません。

- エンジン: Unity 6000.7.1f1（URP）
- 対象: iPhone

## 開き方

Unity Hub で 6000.7.1f1 と iOS Build Support を入れ、「Add project from disk」でこのフォルダを選びます。

## フォルダ

| 場所 | 中身 |
|---|---|
| `Assets/Heyaria/Rules` | 配置と搬入のルール。`UnityEngine` は使えない |
| `Assets/Heyaria/View` | 画面の表示と操作。ルールを参照する |
| `Assets/Heyaria/Tests/Rules` | ルールの単体テスト |
| `dotnet` | 上のルールとテストを、Unity なしで動かすためのプロジェクト（CI で使う） |

## テスト

Unity では、メニューの Window > General > Test Runner を開き、EditMode の「Run All」を押します。

Unity を開かずに動かすとき（.NET 10 SDK が必要。CI と同じ）:

```bash
dotnet test dotnet/Heyaria.Rules.Tests
```

Unity のバッチモードで動かすとき（先に Unity のエディタを閉じる）:

```bash
./scripts/test-unity.sh
```

## 開発の決まり

- 配置と搬入のルールは、Unity に依存しない C# で書いて単体テストを付ける
- 家・家具・お題は JSON のデータで持つ
- Asset Store の素材は再配布できないため `Assets/AssetStore/` に入れ、コミットしない
- コミットの前に `./scripts/check-no-secrets.sh` を実行する

## ライセンス

コードは [MIT](LICENSE) です。
