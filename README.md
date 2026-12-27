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
| `Assets/Heyaria/Data` | 家具の一覧と部屋の JSON |
| `Assets/Heyaria/View` | 画面の表示と操作。ルールを参照する |
| `Assets/Heyaria/Tests/Rules` | ルールの単体テスト |
| `Assets/Heyaria/Tests/View` | 操作の判定・視点・配置の単体テスト（Unity でだけ動く） |
| `Assets/Heyaria/Editor` | iOS 向けのビルド |
| `dotnet` | 上のルールとテストを、Unity なしで動かすためのプロジェクト（CI で使う） |

## テスト

Unity では、メニューの Window > General > Test Runner を開き、EditMode の「Run All」を押します。

Unity を開かずにルールのテストだけを動かすとき（.NET 10 SDK が必要。CI と同じ）:

```bash
dotnet test dotnet/Heyaria.Rules.Tests
```

コマンドですべてのテストを動かすとき（先に Unity のエディタを閉じる。Unity の画面が開き、終わると自動で閉じる）:

```bash
./scripts/test-unity.sh
```

## 操作

シーン `Assets/Scenes/Room.unity` を開いて再生すると、部屋の JSON が箱で表示されます（エディタではマウスが 1 本目の指になる）。

| 操作 | 動き |
|---|---|
| 家具をドラッグ | マスに吸着して動く |
| 家具をタップ | 時計回りに 90 度回る。当たるときは近くへずらし、置ける場所が無ければ首を振って断る |
| 家具の無い所をドラッグ | 視点が回る |
| 2 本指 | 広げると拡大、狭めると縮小、そのまま動かすと見る場所が動く |

- 赤い家具は、壁や家具と重なっているか、部屋の外に出ているか、通り道をふさいでいる。背の高い家具は、梁の下（濃い色の床）でも赤くなる。歩いて行けない窓（水色の床）も赤くなる
- 重なる場所で指を離しても、家具は赤いまま残る。いつでも置き直せる
- 家具の白い帯がある側が正面

## iPhone 向けのビルド

先に Unity のエディタを閉じて実行します。書き出す間は Unity の画面が開き、終わると自動で閉じます。書き出し先は `Builds/`（コミットしない）です。

```bash
./scripts/build-ios.sh simulator
```

シミュレータ用の `.app` ができます（Apple シリコンの Mac 用）。

```bash
./scripts/build-ios.sh device
```

実機用の Xcode プロジェクトができます。Xcode で開き、Unity-iPhone の Signing & Capabilities で「Automatically manage signing」を入れ、自分の Team と Bundle Identifier を選んで実行します。書き出し直すと、Xcode で選んだ設定は消えることがあります。署名の設定は Unity の `ProjectSettings` に書き込みません（公開リポジトリのため）。

## 部屋と家具のデータ

家具の一覧は `Assets/Heyaria/Data/furniture.json`、部屋は `Assets/Heyaria/Data/Rooms` に 1 つずつ書きます。位置と大きさの単位はマスで、左上が (0, 0) です。

- `map`: 間取り。`#` は壁、`.` は床、`b` は梁の下（背の高い家具は置けない）、空白は建物の外
- `passageWidth`: 人が通るのに要る幅。入口 `entrance`（幅が 2 マス以上なら、人の左上のマス）から上下左右に歩いて、行き先 `goals` のそれぞれへ行けなければ「通れない」と判定する。行き先は `cells` のどれか 1 マスに行ければよい
- `placements`: 最初に置いてある家具。`furniture` は家具の一覧の `id` で、`id` は同じ家具を 2 つ置いても区別できる別の名前。`x` と `y` は回したあとの左上のマス、`rotation` は真上から見て時計回りの角度（0、90、180、270）。0 は家具の正面が手前（`y` が増える側）を向く
- 家具の `tall` は背が高い、`flat` はほかの家具の下に敷ける、`walkable` はまたいで歩ける。省くと `false`。これ以外の項目は省けない
- 間取りと家具の大きさは、一辺 100 マスまで

書き間違いは、読み込むときに場所と理由の分かるエラーになります。

## 開発の決まり

- 配置と搬入のルールは、Unity に依存しない C# で書いて単体テストを付ける
- 家・家具・お題は JSON のデータで持つ
- Asset Store の素材は再配布できないため `Assets/AssetStore/` に入れ、コミットしない
- コミットの前に `./scripts/check-no-secrets.sh` を実行する

## ライセンス

コードは [MIT](LICENSE) です。
