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
| `Assets/Heyaria/Data` | 家具の一覧・部屋・雰囲気（お題）の JSON と、ライセンスの一覧 |
| `Assets/Heyaria/View` | 画面の表示と操作。ルールを参照する |
| `Assets/Heyaria/Tests/Rules` | ルールの単体テスト |
| `Assets/Heyaria/Tests/View` | 操作の判定・視点・配置・見た目の単体テスト（Unity でだけ動く） |
| `Assets/Heyaria/Look` | テクスチャ・マテリアル・家具・部屋の見た目（素材の一覧は `CREDITS.md`） |
| `Assets/Heyaria/Editor` | iOS 向けのビルドと、部屋の見た目を作る道具 |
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

シーン `Assets/Scenes/Room.unity` を開いて再生すると、部屋の JSON のとおりに部屋と家具が表示されます（エディタではマウスが 1 本目の指になる）。

| 操作 | 動き |
|---|---|
| 家具をドラッグ | マスに吸着して動く |
| 家具をタップ | 選ぶ。足元が黄色く光り、画面の下（横向きでは右）に色と操作が出る |
| 選んだ家具をもう一度タップ、または「回す」 | 時計回りに 90 度回る。当たるときは近くへずらし、置ける場所が無ければ首を振って断る |
| 色の丸を押す | 選んだ家具の色が変わる |
| 小物の絵を押す | 見ている場所の近くの、空いている所に足す。上限まで置いているか、置ける場所が無ければ知らせる |
| 「しまう」 | 選んだ小物を片付ける（家具には出ない） |
| 家具の無い所をタップ、または「×」 | 選ぶのをやめる |
| 家具の無い所をドラッグ | 視点が回る |
| 左上のお題 | お題と雰囲気を選ぶ。部屋と家具の見た目が変わる。配置と、自分で選んだ色はそのまま残る |
| 「共有」 | 部屋全体を、いま見ている向きから画像（1080 x 1350）にして、iPhone の共有の画面を開く。ボタン・選択の印・赤い表示は写らない |
| 「最初に戻す」 | 確かめてから、家具・色・小物を部屋の最初の状態に戻す（雰囲気はそのまま） |
| 「i」 | 使っているソフトウェアのライセンスを読む。開いている間は、触っても部屋は動かない |
| 2 本指 | 広げると拡大、狭めると縮小、そのまま動かすと見る場所が動く |

- 赤い家具は、壁や家具と重なっているか、部屋の外に出ているか、通り道をふさいでいる。背の高い家具は、梁の下（少し暗い床）でも赤くなる。歩いて行けない窓の前の床も赤くなる
- 重なる場所で指を離しても、家具は赤いまま残る。いつでも置き直せる
- 奥の壁だけが高く見える。視点を回すと入れ替わる
- 見た目をまだ作っていない家具は箱で表示する。白い帯がある側が正面
- 配置・色・小物・雰囲気は、変えるたびに端末の中へ保存し、次に開いたときに続きから始まる（視点は保存しない）
- エディタでは共有の画面は開かず、書き出した画像の場所を Console に出す

## 保存するデータ

`Application.persistentDataPath` の `room.json` に、版の番号・部屋の ID・雰囲気の ID・家具ごとの位置と向きと、自分で選んだ色を書きます。端末の外へは送りません。形は `Assets/Heyaria/Rules/Json/RoomSave.cs` で決めています。

- 壊れている、版が違う、別の部屋のデータだったときは、最初の状態から始めて画面で知らせる
- 家具の一覧が変わっていたら、使えるものだけを戻す。最初からある家具は必ず置き、無くなった小物は飛ばし、無くなった色は最初の色にする
- 色を選んでいない家具には色を書かず、雰囲気に合う色にする
- 雰囲気が書いていない前のデータや、無くなった雰囲気のデータは、一覧の先頭の雰囲気で始める。前のデータで最初の色のままの家具は、色を選んでいないものとして読む
- 前の版を読めなくなる形に変えるときは、`RoomSave.cs` の `Version` を増やす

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
- 家具の `tall` は背が高い、`flat` はほかの家具の下に敷ける、`walkable` はまたいで歩ける。省くと `false`
- 家具の `limit` は部屋に置ける個数（1〜99）。書いた家具は「小物」になり、足したりしまったりできる
- 家具の `colors` は選べる色。先頭が最初の色。色そのものは、ファイルの初めの `colors` に `id`・`name`・`hex`（`#RRGGBB`）で書く
- 省けるのは、`tall`・`flat`・`walkable`・`limit`・`colors` だけ
- 間取りと家具の大きさは、一辺 100 マスまで

雰囲気は `Assets/Heyaria/Data/Styles` に 1 つずつ書きます。

- `id` と `name`: 雰囲気の名前
- `theme`: お題の `id` と `name`
- `colors`: 色を選んでいない家具の色。`furniture` は家具、`color` は色の `id`。書かない家具は、家具の一覧の最初の色になる

書き間違いは、読み込むときに場所と理由の分かるエラーになります。

## 部屋と家具の見た目

床・壁・家具の形とマテリアルはコードから作り、光は雰囲気ごとに前もって計算してあります。間取り、家具の形や質感を変えたら、Unity のメニューの Heyaria > 部屋の見た目を作り直す を実行し、変わったファイルをコミットします。

- 雰囲気ごとの材質・光・家具の形: `Assets/Heyaria/Editor/Look` の `NordicStyle.cs` と `NordicFurniture.cs`、`HotelStyle.cs` と `HotelFurniture.cs`
- 使えるテクスチャ: 同じ場所の `LookPattern.cs`
- 選べる色: `Assets/Heyaria/Data/furniture.json`（作り直さなくてよい）
- 画面のパネルとボタン、書き出す画像の文字: `Assets/Heyaria/View/Ui`（大きさや色は `Heyaria.tss`、ライセンスの画面は `Licenses.uss`）
- 光の計算の細かさ: `Assets/Heyaria/Editor/Look/RoomBaker.cs`

雰囲気を足すときは、`Data/Styles` に JSON を書き、`NordicStyle.cs` にならって仕上げ・光・家具を書いて、`LookStyle.cs` の `All()` に足してから、同じメニューを実行します。選ぶ画面には自動で並びます。`All()` の先頭が、初めて遊ぶときの雰囲気です。

作り直すまでは、変えた間取りは光のない単色の床と壁で表示されます。外から素材を足すときは、再配布できるライセンスのものだけを使い、`Assets/Heyaria/Look/CREDITS.md` に書きます。

## 開発の決まり

- 配置と搬入のルールは、Unity に依存しない C# で書いて単体テストを付ける
- 家・家具・雰囲気は JSON のデータで持つ
- Asset Store の素材は再配布できないため `Assets/AssetStore/` に入れ、コミットしない
- コミットの前に `./scripts/check-no-secrets.sh` を実行する

## ライセンス

コードは [MIT](LICENSE)、外部の素材は CC0（[一覧](Assets/Heyaria/Look/CREDITS.md)）です。

アプリに入るソフトウェアの著作権表示は `Assets/Heyaria/Data/licenses.txt` に書き、アプリの「i」で読めます。`# ` で始まる行が見出し、ほかは 1 行が 1 段落です。`{year}` は今の年に置き換わります。

- パッケージや素材を足す・版を上げるときは、同梱の `Third Party Notices.md` と、ソースやシェーダーの冒頭の著作権表示を確かめ、要るものを原文のまま足す
- Unity の版を上げるときは、iOS に書き出したあとの `Il2CppOutputProject/IL2CPP` の `external` と `libil2cpp` も確かめる
