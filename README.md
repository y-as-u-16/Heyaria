# Heyaria

日本の間取りの部屋を、住む人の希望に合わせて飾り、引き渡すゲームです。依頼なしで自由に飾ることもできます。家具を運び入れる短いパズルがおまけで付きます。

> 試作中です。まだ遊べません。

- エンジン: Unity 6000.7.1f1（URP）
- 対象: iPhone

## 開き方

Unity Hub で 6000.7.1f1 と iOS Build Support を入れ、「Add project from disk」でこのフォルダを選びます。

## フォルダ

| 場所 | 中身 |
|---|---|
| `Assets/Heyaria/Rules` | 配置と搬入のルール。`UnityEngine` は使えない |
| `Assets/Heyaria/Data` | 家具の一覧・部屋・雰囲気（お題）・依頼の JSON と、ライセンスの一覧 |
| `Assets/Heyaria/View` | 画面の表示と操作。ルールを参照する |
| `Assets/Heyaria/Tests/Rules` | ルールの単体テスト |
| `Assets/Heyaria/Tests/View` | 操作の判定・視点・配置・見た目の単体テスト（Unity でだけ動く） |
| `Assets/Heyaria/Look` | テクスチャ・マテリアル・家具・部屋の見た目（素材の一覧は `CREDITS.md`） |
| `Assets/Heyaria/Sounds` | 効果音と曲（`design/sounds` のコードで作る） |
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
| 家具をタップ | 選ぶ。足元が黄色く光り、画面の下（横向きでは右）に、色の名前・色の丸・操作が出る |
| 選んだ家具をもう一度タップ、または「回す」 | 時計回りに 90 度回る。当たるときは近くへずらし、置ける場所が無ければ首を振って断る |
| 色の丸を押す | 選んだ家具の色が変わる |
| 小物の絵を押す | 見ている場所の近くの、空いている所に足す。上限まで置いているか、置ける場所が無ければ知らせる。お礼の家具は、もらうと並び、どの部屋でも使える。並びきらない小物は、指で送ると出る |
| 「しまう」 | 選んだ小物を片付ける（家具には出ない） |
| 曲がった矢印のボタン | 左はひとつ戻す、右はやり直す。動かす・回す・色・小物・雰囲気・「最初に戻す」を、続けて 100 回まで戻せる。できないときは薄くなる。別の部屋に移るか、アプリを閉じると、それまでの操作は戻せない |
| 家具の無い所をタップ、または「×」 | 選ぶのをやめる |
| 家具の無い所をドラッグ | 視点が回る |
| 左上のお題（自由に飾るとき）、または「メニュー」の「お題と雰囲気」 | お題と雰囲気を選ぶ。部屋と家具の見た目が変わる。配置と、自分で選んだ色はそのまま残る |
| 「共有」（自由に飾るとき）、または「メニュー」の「画像を共有」 | 部屋全体を、いま見ている向きから画像（1080 x 1350）にして、iPhone の共有の画面を開く。ボタン・選択の印・赤い表示は写らない |
| 「中から見る」 | 部屋の中に立つ人の目線になる。なぞると見回し、床や家具をタップするとその近くまで歩く。家具は動かせない。「上から見る」で戻る |
| 「メニュー」の「最初に戻す」 | 確かめてから、家具・色・小物を部屋の最初の状態に戻す（雰囲気はそのまま）。つづきの依頼では、前に引き渡した部屋に戻す |
| 「メニュー」の「ライセンス」 | 使っているソフトウェアのライセンスを読む。開いている間は、触っても部屋は動かない |
| 「メニュー」の「効果音」「曲」「振動」 | 押すたびに入れるか切るかが変わる。設定は端末に残る |
| 2 本指 | 広げると拡大、狭めると縮小、そのまま動かすと見る場所が動く |

依頼で遊ぶとき:

| 操作 | 動き |
|---|---|
| 「メニュー」の「依頼をえらぶ」 | 住む人か「自由に飾る」を選ぶ。自由に飾る部屋は、間取り（1LDK A・1LDK B）ごとに別で残る。初めの 3 人は最初から選べ、あとの依頼（1 人が 2 件、2 人暮らしが 2 件）は、カードに書いてある人に引き渡すと開く。条件の人たちに引き渡すと、前に引き渡した人から「つづきの手紙」が届き、先頭に並ぶ。人を選ぶと手紙と希望が読め、そこから飾り始める。つづきの依頼は前に引き渡した部屋から始まり、希望は新しいものと前からのものに分けて見せる。部屋は人ごとに別で、いつでも行き来できる |
| 左上の希望をタップ | ヒントが出て、床に目印が付く。緑は使う床、紫は避ける床。色の希望では、色を替える家具のまわりが緑になる。もう一度見ても、いくつ見ても無料。2 人の依頼では、どちらの希望かが名前の札で分かり、自分の希望がすべてかなった人は一覧の上に「うれしい」と出る |
| 「引き渡す」 | 「必ず」の希望がすべてかない、赤い所が無ければ引き渡せる。まだなら、何が足りないかを知らせる。引き渡すと、写真がアルバムに残り、住む人が玄関から入ってきて、かなえた希望の場所で 10〜20 秒過ごす（画面をタップすると、とばせる）。そのあと、かなえた希望と置き方に合わせたセリフが出る。お礼のある人からは、初めて引き渡したときに新しい家具をもらえる。そのあとも同じ部屋を飾れて、何度でも引き渡せる |
| 「メニュー」の「アルバム」 | 引き渡した部屋の写真とセリフを見返す。つづきの依頼は、前の部屋の写真と並べて見比べられる（引き渡した直後も同じ） |

初めて開いたときは、だれの部屋を飾るかを選ぶ画面から始まります。2 回目からは、前に飾っていた部屋の続きから始まります。

- 赤い家具は、壁や家具と重なっているか、部屋の外に出ているか、通り道をふさいでいる。背の高い家具は、梁の下（少し暗い床）でも赤くなる。歩いて行けない窓の前の床も赤くなる
- 重なる場所で指を離しても、家具は赤いまま残る。いつでも置き直せる
- 奥の壁だけが高く見える。視点を回すと入れ替わる
- 中から見るときは、赤い表示を出さない。入口から歩いて行けない所でも、床が空いていれば立てる。戻って入り直すと、前に見ていた場所から始まる
- 見た目をまだ作っていない家具は箱で表示する。白い帯がある側が正面
- iPhone の消音のときは、効果音も曲も鳴らない。ほかのアプリで音楽を流しているときは、それを止めず、曲だけを休む
- 配置・色・小物・雰囲気は、変えるたびに端末の中へ保存し、次に開いたときに続きから始まる（視点は保存しない）
- エディタでは共有の画面は開かず、書き出した画像の場所を Console に出す

## 保存するデータ

`Application.persistentDataPath` に、次のファイルを書きます。端末の外へは送りません。

| ファイル | 中身 |
|---|---|
| `room.json` | 自由に飾る部屋（1LDK A） |
| `room-<間取りの ID>.json` | 自由に飾る部屋（ほかの間取り）。形は `room.json` と同じ |
| `request-<依頼の ID>.json` | 依頼ごとの部屋。形は `room.json` と同じ |
| `handed-<依頼の ID>.json` | 最後に引き渡したときの部屋の写し。形は `room.json` と同じ |
| `start-<依頼の ID>.json` | つづきの依頼の、始まりの部屋。形は `room.json` と同じ |
| `play.json` | 飾っている依頼と、最後に自由に飾った間取り、アルバムの記録（名前・日付・セリフ・写真のファイル名）、お礼を知らせた依頼、届いたことを知らせたつづきの手紙。形は `Assets/Heyaria/Rules/Json/PlayRecord.cs` で決めている |
| `album/<依頼の ID>-<番号>.jpg` | アルバムの写真 |

効果音・曲・振動の入り切りは、ファイルではなく Unity の `PlayerPrefs`（iOS の UserDefaults）に残します。

アルバムのセリフは文のまま残すので、あとで依頼の文を直しても、前の記録は変わりません。`play.json` が壊れていたら `play.json.broken` に写しを残し、選ぶ画面で知らせます。部屋は別のファイルなので残ります。

お礼でもらった家具の数と、開いている依頼は保存せず、アルバムの記録から毎回数えます。前の版で引き渡した分も、次に開いたときに届きます。`play.json` が壊れてお礼が消えても、部屋に置いてある家具と、飾りかけの依頼は残り、引き渡し直すとまたもらえます。

つづきの依頼は、選んだときに、前の依頼の `handed-` を `start-` に写して始まりの部屋にします。一度でも飾りを変えたら、そのあと前の部屋を引き渡し直しても、始まりは変わりません。見比べる「前の部屋」の写真は、つづきを引き渡す前の、いちばん新しいものです。`handed-` が無い前の版のデータや、読めないときは、前の依頼の `request-` から始めます。

部屋のファイルには、版の番号・部屋の ID・雰囲気の ID・家具ごとの位置と向きと、自分で選んだ色を書きます。形は `Assets/Heyaria/Rules/Json/RoomSave.cs` で決めています。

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

### TestFlight への配信

マージしても配信されません。上げたいときに、`main` を最新にし、Unity のエディタを閉じて実行します。途中で 1Password の承認を求められます。

```bash
./scripts/release-testflight.sh
```

`main` の最新でないときや、コミットしていない変更があるときは、何もせずに止まります。ビルド番号は、TestFlight の最新に 1 を足した番号になります。`Builds/iOS-device` は書き出し直されます。

最初に 1 回だけ、次の準備をします。

1. Apple Developer で Bundle ID `com.egi-engineer.Heyaria` を登録し、App Store Connect でアプリ「Heyaria」を作る
2. 要るものを入れる。Xcode、`.ruby-version` の Ruby（rbenv なら `rbenv install`）、1Password CLI（`brew install 1password-cli` のあと、1Password アプリの「設定 → 開発者」で「1Password CLI と連携」をオンにする）。証明書リポジトリを SSH で読めることも要る
3. `bundle install` を実行する
4. リポジトリの直下に `.env.fastlane`（コミットしない）を作る。1 行に 1 つ、`名前=op://<保管庫>/<項目>/<欄>` の形で、値ではなく 1Password の参照を書く。要る名前は `DEVELOPMENT_TEAM`・`MATCH_GIT_URL`（これだけは参照でなく SSH の URL）・`MATCH_PASSWORD`・`APP_STORE_CONNECT_KEY_ID`・`APP_STORE_CONNECT_ISSUER_ID`・`APP_STORE_CONNECT_API_KEY`（.p8 の中身）
5. `op run --env-file=.env.fastlane -- bundle exec fastlane next_build_number` で、鍵とアプリの登録を確かめる（何も作らない）
6. `op run --env-file=.env.fastlane -- bundle exec fastlane setup_certificates` で、プロファイルを作る

鍵が無くても、書き出しから署名なしの Release アーカイブまでを試せます。`bundle install` を済ませ、Unity のエディタを閉じて実行します。

```bash
bundle exec fastlane rehearse
```

App アイコンの元の絵は `design/app-icon.svg` です。変えるときは、1024 x 1024・透過なしの PNG に書き出して `Assets/Heyaria/Look/AppIcon.png` を置き換えます。

## 部屋と家具のデータ

家具の一覧は `Assets/Heyaria/Data/furniture.json`、部屋は `Assets/Heyaria/Data/Rooms` に 1 つずつ書きます。位置と大きさの単位はマスで、左上が (0, 0) です。

- `map`: 間取り。`#` は壁、`.` は床、`b` は梁の下（背の高い家具は置けない）、空白は建物の外
- `passageWidth`: 人が通るのに要る幅。入口 `entrance`（幅が 2 マス以上なら、人の左上のマス）から上下左右に歩いて、行き先 `goals` のそれぞれへ行けなければ「通れない」と判定する。行き先は `cells` のどれか 1 マスに行ければよい
- `placements`: 最初に置いてある家具。`furniture` は家具の一覧の `id` で、`id` は同じ家具を 2 つ置いても区別できる別の名前。`x` と `y` は回したあとの左上のマス、`rotation` は真上から見て時計回りの角度（0、90、180、270）。0 は家具の正面が手前（`y` が増える側）を向く
- 家具の `tall` は背が高い、`flat` はほかの家具の下に敷ける、`walkable` はまたいで歩ける、`soft` は布でできていて置く音がやわらかい。省くと `false`
- 家具の `limit` は部屋に置ける個数（1〜99）。書いた家具は「小物」になり、足したりしまったりできる。依頼のお礼（`gift`）でもらう家具では、お礼を全部もらったときの個数を書く。もらうまでは一覧に出ない
- 家具の `colors` は選べる色。先頭が最初の色。色そのものは、ファイルの初めの `colors` に `id`・`name`・`hex`（`#RRGGBB`）で書く
- 省けるのは、`tall`・`flat`・`walkable`・`soft`・`limit`・`colors` だけ
- 間取りと家具の大きさは、一辺 100 マスまで

雰囲気は `Assets/Heyaria/Data/Styles` に 1 つずつ書きます。

- `id` と `name`: 雰囲気の名前
- `theme`: お題の `id` と `name`
- `colors`: 色を選んでいない家具の色。`furniture` は家具、`color` は色の `id`。書かない家具は、家具の一覧の最初の色になる

書き間違いは、読み込むときに場所と理由の分かるエラーになります。

## 依頼のデータ

依頼は `Assets/Heyaria/Data/Requests` に 1 件 1 ファイルで書き、`Room.unity` の RoomScreen の `Request Data` に並べます。ファイル名は中の `id`（小文字の英数字と `-`）と同じにします。

- `name`・`title`・`letter`: 住む人の名前、どんな部屋か（写真にも入る）、手紙
- `gift`: 引き渡したお礼。`furniture` は `limit` のある家具の `id`、`say` は渡すときのセリフ。1 人が 1 つだけくれる。同じ家具を 2 人が渡すと、2 つ置ける。省くとお礼なし
- `room`: 飾る部屋の `id`。省くと、RoomScreen の `Room Data`（1LDK A）
- `residents`: 2 人で暮らす依頼のときに、2 人分書く。`name` は名前、`happyGreeting` は、その人の希望だけがすべてかなったときの最初のセリフ。1 人の依頼では書かない
- `opensAfter`: この依頼が開くまでに引き渡す依頼の `id`。省くと最初から選べる
- `continues`: つづきの依頼にするときに書く。`request` は前の依頼の `id`（`opensAfter` にも書く）。前に引き渡した部屋から始まり、条件がそろうまでは選ぶ画面に並ばない。`memories` は前の部屋を覚えているセリフで、`furniture`（小物でない家具）が前と同じ所なら `is` が `kept` のもの、動いていれば `moved` のものを、それぞれ先頭の 1 つずつ言う。前の依頼と同じ希望には、同じ `id` を付ける
- `wishes`: 希望。`text` は一覧に出す文、`hint` はヒント、`required` が `true` なら必ずかなえる希望。`conditions` がすべて合うとかなう（2 つ以上なら、同じ家具についての条件にする）。2 人の依頼では `from` にだれの希望かを書く。省くと「ふたり」の希望になる。どちらの人にも、自分の希望が 1 つ以上要る
- `thanks`: その希望がかなったときのセリフ。上から順に見て、`when` がすべて合う最初の 1 つを言う。最後は `when` を書かない
- `greeting`・`greetingForAll`・`closing`: 最初のセリフ、全部かなえたときの最初のセリフ、最後のセリフ
- `stays`: 引き渡したあとの場面で、住む人がすること。`do` は `sit`・`sleep`（`at` の家具で）、`look`（`at` の家具か、省くと窓をながめる）、`yoga`・`dance`（空いた床で）。`wish` を書くと、その希望がかなったときだけする。2 人の依頼では `who` に名前を書く。後ろに書いたものほど優先し、1 人なら 2 つ、2 人なら 1 つずつ見せる。道がふさがっていてできないものはとばし、何もできなければ窓の外をながめる。前に家具がぴったり付いたソファには、足がめり込むので座らない（テーブルと机は、下に足が入るので座る）
- `remarks`: 希望のほかに置き方に気づいて言うセリフ。`when` が合うものを上から 2 つまで言う

`conditions` と `when` に書ける条件:

| `kind` | 合うとき |
|---|---|
| `near` | `what` の家具が、`to` から `within` マス以内にある。`count` を書くと、同じ 1 つの `to` のそばにその数だけ要る。壁の向こうは数えない |
| `far` | `what` の家具が、`from` から `atLeast` マス以上はなれている。壁で仕切られていれば、はなれていることにする。どちらかの家具を置いていなければ合わない |
| `sees` / `hidden` | `from` から `to` が見える / 見えない。家具から見るときは、正面と左右 45 度まで。壁と、冷蔵庫や本棚のような背の高い家具（幅 2 マス以上）がさえぎる。どちらかの家具を置いていなければ、見えるも見えないも合わない |
| `faces` | `who` の家具の正面のすぐ前のマスに、`to` の家具がある。`count` を書くと、同じ 1 つの `to` にその数だけ向いている |
| `colored` | 見えている色が `color` の家具が、`count` 個以上ある |
| `matching` | `furniture` に並べた種類（2 つ以上）のすべてに、同じ色のものが 1 つずつある |
| `palette` | `furniture` に並べた種類に使っている色が、合わせて `atMost` 色まで。部屋に無い種類は数えない。`needs` に書いた種類は、部屋に無いとかなわない |
| `open` | 何も置いていない床が `width` × `depth` マスある（ラグは敷いてよい）。`touching` を書くと、そこに面している床だけを数える。家具を書くと、そのすぐとなりから広がる床を数える |

色の条件は、自分で選んだ色だけでなく、雰囲気に合わせた最初の色でも確かめます。おしゃれさに点を付けないように、色の希望は必ずかなえる希望にしません。

場所には、家具の `id`・`entrance`・`window`（どの窓でも）・`window:<goals の id>` を書けます。

テスト（`RequestDataTests.cs`）が、最初の配置では必ずの希望がかなっていないこと、もらった家具を足しただけではまずそろわないこと、全部の希望を同時にかなえる置き方があることを、自動で置き方を探して確かめます。お礼と開く条件が最後までつながることも確かめます。つづきの依頼（`FollowUpDataTests.cs`）では、前の希望をかなえた部屋に家具を足しただけではまず引き渡せないことと、残した所と動かした所のセリフがあることも確かめます。依頼を足したら、`RequestSamples.cs` の `FirstLetters`・`FollowUps`・`Pairs`（2 人の依頼）のどれかと、`SampleRoom.cs` の `Requests` にも足します。希望に小物が要るなら `RequestSamples.cs` の `NeededFor`、色の希望があるなら `WishedColors` と `ColorWishDataTests.cs` の `ColorWishes` にも書きます。

## 部屋と家具の見た目

床・壁・家具の形とマテリアルはコードから作り、光は雰囲気ごとに前もって計算してあります。間取り、家具の形や質感を変えたら、Unity のメニューの Heyaria > 部屋の見た目を作り直す を実行し、変わったファイルをコミットします。

- 雰囲気ごとの材質・光・家具の形: `Assets/Heyaria/Editor/Look` の `NordicStyle.cs` と `NordicFurniture.cs`、`HotelStyle.cs` と `HotelFurniture.cs`、`ClassicStyle.cs` と `ClassicFurniture.cs`
- 使えるテクスチャ: 同じ場所の `LookPattern.cs`
- ベッドに掛けて縁から垂らす布の形: 同じ場所の `DrapedCloth.cs`
- 選べる色: `Assets/Heyaria/Data/furniture.json`（作り直さなくてよい）
- 画面のパネルとボタン、書き出す画像の文字: `Assets/Heyaria/View/Ui`（大きさや色は `Heyaria.tss`、ライセンスの画面は `Licenses.uss`、依頼の画面は `Play.uss`）
- 画面の文字に使うフォント: `Assets/Heyaria/View/Ui/SystemFont.cs`。ここに書いたフォントに無い文字は四角で出るので、文を足したら `SystemFontTests` で確かめる
- 起動画面の色: `Assets/Heyaria/Editor/LaunchScreen.storyboard`。先頭の雰囲気の、部屋の外側の色に合わせる
- 光の計算の細かさ: `Assets/Heyaria/Editor/Look/RoomBaker.cs`

人の目線で見る部屋は、天井と高い壁のある別の部屋として作り、光も別に計算してあります。上のメニューで一緒に作り直されます。人の目線の部屋だけを変えたときは、Heyaria > 人の目線の部屋だけを作り直す を実行すると、上から見る部屋の光を変えずに済みます。家具だけを足したり直したりしたときは、Heyaria > 家具だけを作り直す が数秒で終わります。

`Room.unity` に置いてあるのは 1LDK A だけです。ほかの間取り（1LDK B）の見た目は `Assets/Heyaria/Resources/RoomStages` にまとめ、起動を遅くしないように、使うときに読み込みます。その間取りを変えたとき、床・壁・光・人の目線の部品（`EyeLevel*.cs`）を変えたときは、Heyaria > ほかの間取りの見た目を作り直す を実行します。間取りを増やすときは、部屋の JSON を RoomScreen の `Other Room Data` に並べ、`RoomStageBuilder.cs` の `RoomIds` に `id` を足します。

- 形: `EyeLevelParts.cs` と `EyeLevelMeshes.cs`。カーテンは `EyeLevelCurtain.cs`、窓の外の手すりと景色は `EyeLevelOutside.cs`、照明の位置と形は `EyeLevelLamp.cs`
- 天井・ドア・カーテン・照明の色と光の強さ、窓の外の絵: `NordicStyle.cs` などの `EyeLevelFinish`。絵を足すなら、`Look/Textures` に `<名前>.jpg` を置いて `OutsidePicture` に名前を書く
- 目の高さと画角: `Assets/Heyaria/View/Controls/EyeCamera.cs`。家具の背を低めに作ってあるので、目の高さも実際より低い

雰囲気を足すときは、次の順に進めます。選ぶ画面には自動で並びます。

1. `Data/Styles` に `<id>.json` を書く。ファイル名は中の `id` と同じにする
2. `NordicStyle.cs` にならって仕上げ・光・家具・人の目線の仕上げ（`EyeLevelFinish`）を書き、`LookStyle.cs` の `All()` に足す。先頭が、初めて遊ぶときの雰囲気になる
3. テクスチャを足すなら、`Look/Textures` に `<名前>_diff.jpg` と `<名前>_nor_gl.jpg` を置き、`LookPattern.cs` に書く。近くで見る床とテーブルの色は、名前に `floor`・`parquet`・`_table_` のどれかが入っていると細かいまま使う。織り目を見せる布の凹凸は、`_linen_` を入れる。環境光を替えるなら `<名前>.exr` を置き、`RoomLight` の `Sky` に名前を書く
4. 既製の家具の形を使うなら、`Look/Models` に `.obj` を置く。色替えで変える所と変えない所を `g <名前>` で分け、正面を Z の正の向きにする。三角形は 1 つの家具で 1 万まで（テストで確かめる）
5. 同じメニューを実行する。途中で失敗したら、もう一度最後まで実行する（途中の光が混ざるため）

選ぶ画面の小さな絵もこのメニューが作ります。最初の配置や最初の色を変えたら、作り直します。

作り直すまでは、変えた間取りは光のない単色の床と壁で表示されます。外から素材を足すときは、再配布できるライセンスのものだけを使い、`Assets/Heyaria/Look/CREDITS.md` に書きます。

## 音と振動

音はすべてコードで合成したものです。直すときは `design/sounds/make.mjs` を書き換え、書き出された `Assets/Heyaria/Sounds` の wav もコミットします（Node.js だけで動き、何度作っても同じ音になる）。

```bash
node design/sounds/make.mjs
```

- どの場面で何を鳴らすか: `Assets/Heyaria/View/Feel/RoomFeel.cs`。家具が大きいほど、置く音は低くなる
- 場面を足すとき: `SoundKind.cs` と `SoundSet.cs` に足し、`Sounds.asset` に音を入れる
- 音の読み込みは、起動を遅くしないように部屋が見えてから始める。音の設定の「Preload Audio Data」は入れない（テストで確かめる）
- 消音と、ほかのアプリの音楽を止めないことは、Player Settings の「Mute Other Audio Sources」を切ってあることによる
- 振動の強さ: `DeviceHaptics.cs`。シミュレータでは振動しないので、iPhone で確かめる

## 開発の決まり

- 配置と搬入のルールは、Unity に依存しない C# で書いて単体テストを付ける
- 家・家具・雰囲気は JSON のデータで持つ
- Asset Store の素材は再配布できないため `Assets/AssetStore/` に入れ、コミットしない
- コミットの前に `./scripts/check-no-secrets.sh` を実行する

## Unity の版を上げるとき

- `SystemFont.cs` は Unity の中の名前に頼って起動を速くしている。`SystemFontTests` を動かし、iPhone での起動の速さも確かめる
- `licenses.txt` の「Unity Player」で始まる部分を、新しい版の公式の一覧に写し直す（下の「ライセンス」）。写し直すまで `LicenseNoticeTests` が落ちる

## ライセンス

コードは [MIT](LICENSE)、外部の素材は CC0（[一覧](Assets/Heyaria/Look/CREDITS.md)）です。

アプリに入るソフトウェアの著作権表示は `Assets/Heyaria/Data/licenses.txt` に書き、アプリの「メニュー」の「ライセンス」で読めます。`# ` で始まる行が見出し、ほかは 1 行が 1 段落です。`{year}` は今の年に置き換わります。

- パッケージや素材を足す・版を上げるときは、同梱の `Third Party Notices.md` と、ソースやシェーダーの冒頭の著作権表示を確かめ、要るものを原文のまま足す
- Unity の版を上げるときは、iOS に書き出したあとの `Il2CppOutputProject/IL2CPP` の `external` と `libil2cpp` も確かめる

Unity 本体に入っているソフトの表示は、次のように決めています（2026-12-30 に 6000.7.1f1 で確認）。

- **Unity 本体の部品**: 載せる。Unity が版ごとに出している一覧「Third Party Notices」の `Player-iOS-IL2CPP-<版>.pdf`（[リリースのページ](https://unity.com/releases/editor/whats-new/6000.7.1f1)の下のほう、[説明](https://support.unity.com/hc/en-us/articles/17460811610772-What-is-a-Third-Party-Notice-TPN-file)）の、部品の一覧とライセンス文を写す。前置き・ページの頭書きと脚注・飾りの線は除き、改行は段落に合わせて直す。見出しの形は今のものにそろえ、`LicenseNoticeTests` の件数も直す。見出しの版は、中身を写し終えてから変える
- **PhysX と FMOD**: 載せない。本体に名前は見えるが（NvCloth・Enlighten・Umbra も同じ）、上の一覧には商用の部品としても載っていない。Unity が別の契約で使っているとみられる（推測。Unity には確かめていない）
- **組み込みシェーダー**: 載せる。ソースの冒頭に Unity の著作権と MIT ライセンスとある
- **Burst**: Unity のパッケージとして著作権の 1 行を載せる。Burst が作るコードには SLEEF と、おそらく LLVM の一部が混ざる。LLVM の古いライセンス（NCSA）は機械語で配るときも表示を求めるので載せる。SLEEF（Boost）と LLVM の今のライセンスは、機械語なら求めない
- **`Color.hlsl`**: ACES の近似式の出典 [BakingLab](https://github.com/TheRealMJP/BakingLab) は MIT なので載せる。ほかの出典は短い計算式の参考なので載せない（sRGB の近似と AMD のトーンマップは、ページにライセンスの記載が無いことを確かめた。残りは開いていない）
- **`NormalReconstruction.hlsl`**: 載せない。デカールだけが使うコードで、このアプリには入らない。デカールを使うときは確かめ直す
- **`LensFlareCommon.hlsl`**: 出典の Shadertoy のページを開けず、条件を確かめられない。使っていない機能なので、`Mobile_RPAsset` と `PC_RPAsset` の「Data Driven Lens Flare」を切って、アプリに入らないようにしている（ビルドのログで、残る種類が 0 になることを確かめた）
