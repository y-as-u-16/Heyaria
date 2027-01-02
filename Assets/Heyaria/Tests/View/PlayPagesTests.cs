using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Heyaria.View.Tests
{
    public class PlayPagesTests
    {
        private static readonly ResidentRequest Haru = SampleRoom.Requests[0];

        private string folder;
        private UiStage stage;
        private PlaySession session;
        private PlayPages pages;
        private List<ResidentRequest> picked;
        private List<Room> pickedRooms;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            folder = Path.Combine(Application.temporaryCachePath, nameof(PlayPagesTests));
            DeleteFolder();
            Directory.CreateDirectory(folder);
            stage = new UiStage();
            session = new PlaySession(folder, new[] { SampleRoom.Layout.WithStyle(SampleRoom.Styles[0]), SampleRoom.LayoutB.WithStyle(SampleRoom.Styles[0]) }, SampleRoom.Catalog, SampleRoom.Styles, SampleRoom.Requests);
            session.SwitchTo(Haru, session.OpenCurrent(out _), out _);
            pages = new PlayPages(stage.Root, session);
            picked = new List<ResidentRequest>();
            pages.RequestPicked += picked.Add;
            pickedRooms = new List<Room>();
            pages.FreeRoomPicked += pickedRooms.Add;
            yield return UiStage.WaitForLayout();
        }

        [TearDown]
        public void TearDown()
        {
            stage.Dispose();
            DeleteFolder();
        }

        [UnityTest]
        public IEnumerator 人を選んで手紙を読んでから飾り始める()
        {
            pages.ShowHome(true);
            yield return UiStage.WaitForLayout();
            yield return ClickCard("haru");
            yield return UiStage.WaitForLayout();
            Assert.That(picked, Is.Empty, "選んだだけでは始めない");
            Assert.That(stage.ShownTexts(), Does.Contain(Haru.Letter));
            Assert.That(stage.ShownTexts().Any(text => text.Contains("北欧風")), Is.True, "始まりの雰囲気と、変え方");

            stage.Click("この部屋を飾る");

            Assert.That(picked, Is.EqualTo(new[] { Haru }));
            Assert.That(stage.ShownTexts(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator 手紙はその依頼の始まりの雰囲気とおまかせを説明する()
        {
            pages.ShowHome(true);
            yield return UiStage.WaitForLayout();
            yield return ClickCard("sota");
            yield return UiStage.WaitForLayout();

            Assert.That(stage.ShownTexts().Any(text => text.Contains("ホテル風")), Is.True);
            Assert.That(stage.ShownTexts().Any(text => text.Contains("決まった答えがありません")), Is.True);
        }

        [UnityTest]
        public IEnumerator 飾りかけの部屋の手紙では始まりの雰囲気を話さない()
        {
            session.SwitchTo(Haru, SampleRoom.Layout.WithStyle(SampleRoom.Styles[0]), out _);
            session.Keep(SampleRoom.ReadyForHaru.WithStyle(SampleRoom.Styles[2]));
            pages.ShowHome(true);
            yield return UiStage.WaitForLayout();
            yield return ClickCard("haru");
            yield return UiStage.WaitForLayout();

            Assert.That(stage.ShownTexts(), Does.Contain(Haru.Letter));
            Assert.That(stage.ShownTexts().Any(text => text.Contains("北欧風")), Is.False);
        }

        [UnityTest]
        public IEnumerator 手紙を閉じると選ぶ画面に戻る()
        {
            pages.ShowHome(false);
            yield return UiStage.WaitForLayout();
            yield return ClickCard("haru");
            yield return UiStage.WaitForLayout();

            UiStage.Click(CloseOf("letter"));

            Assert.That(stage.ShownTexts(), Does.Contain("自由に飾る　1LDK A").And.Not.Contain(Haru.Letter));
            Assert.That(picked, Is.Empty);
        }

        [UnityTest]
        public IEnumerator 自由に飾る間取りを選ぶと依頼なしで始まる([Values("1ldk-a", "1ldk-b")] string roomId)
        {
            pages.ShowHome(false);
            yield return UiStage.WaitForLayout();
            Assert.That(CloseOf("home").resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden), "初めてなら、選ぶまで閉じられない");

            yield return ClickCard($"free-{roomId}");

            Assert.That(picked, Is.Empty);
            Assert.That(pickedRooms.Select(room => room.Id), Is.EqualTo(new[] { roomId }));
            Assert.That(stage.ShownTexts(), Is.Empty);
        }

        [Test]
        public void 途中の依頼と引き渡した依頼が分かる()
        {
            pages.ShowHome(true);
            Assert.That(stage.Root.Query(className: "home-badge").ToList(), Is.Empty);

            session.Keep(SampleRoom.ReadyForHaru.WithStyle(SampleRoom.Styles[0]));
            pages.ShowHome(true);
            Assert.That(stage.ShownTexts(), Does.Contain("とちゅう 2 / 5"));

            HandOver();
            pages.ShowHome(true);
            Assert.That(stage.ShownTexts(), Does.Contain("引き渡しずみ").And.Contain("アルバム（1）"));
        }

        [UnityTest]
        public IEnumerator 引き渡すとセリフを見せほかの依頼へ進める()
        {
            var entry = HandOver();
            pages.ShowHandedOver(entry, true, session.ReceiveGifts());
            yield return UiStage.WaitForLayout();
            Assert.That(stage.ShownTexts(), Is.SupersetOf(entry.Speech));
            Assert.That(stage.Root.Query(className: "page-notice").ToList(), Is.Empty);
            AssertHasPicture(stage.Root.Q(className: "story-photo"));

            var body = stage.Root.Q("story").Q<ScrollView>();
            body.ScrollTo(body.Query<Label>(className: "decor-button").ToList().First());
            yield return UiStage.WaitForLayout();
            stage.Click("ほかの依頼を見る");
            Assert.That(stage.ShownTexts(), Does.Contain("自由に飾る　1LDK A").And.Not.Contain(entry.Speech[0]));

            pages.ShowHandedOver(entry, false, session.ReceiveGifts());
            Assert.That(stage.ShownTexts().Any(text => text.Contains("残せませんでした")), Is.True);
        }

        [UnityTest]
        public IEnumerator 長い感想は初めの数行と挨拶だけを見せボタンで残りを読める()
        {
            var lines = new[] { "1 行め", "2 行め", "3 行め", "4 行め", "5 行め", "6 行め", "では" };
            pages.ShowHandedOver(new AlbumEntry("haru", "ハルさん", "題", "2026/12/01", null, new[] { "希望" }, lines), true, session.ReceiveGifts());
            yield return UiStage.WaitForLayout();
            Assert.That(SpeechLines(), Is.EqualTo(new[] { "1 行め", "2 行め", "3 行め", "4 行め", "では" }));

            var more = stage.Root.Q(className: "speech-more");
            stage.Root.Q("story").Q<ScrollView>().ScrollTo(more);
            yield return UiStage.WaitForLayout();
            stage.Click("ほかの感想も読む（2）");

            Assert.That(SpeechLines(), Is.EqualTo(lines));
            Assert.That(stage.Root.Q(className: "speech-more"), Is.Null);
        }

        [Test]
        public void 二人の会話は話し手ごとに名前を付ける()
        {
            var lines = new[] { "カホ「おはよう。」リク「おやすみ。」" };
            pages.ShowHandedOver(new AlbumEntry("kaho-riku", "カホさんとリクさん", "題", "2026/12/01", null, new[] { "希望" }, lines), true, session.ReceiveGifts());

            Assert.That(SpeechLines(), Is.EqualTo(new[] { "おはよう。", "おやすみ。" }));
            Assert.That(stage.Root.Query<Label>(className: "speech-who").ToList().Select(label => label.text), Is.EqualTo(new[] { "カホ", "リク" }));
        }

        [UnityTest]
        public IEnumerator 場面の言葉は話している間だけ出て画面のどこでもとばせる()
        {
            var cover = new SceneCover(stage.Root);
            var skipped = 0;
            cover.Skipped += () => skipped++;
            cover.SetShown(true);

            cover.Say(new SpokenLine("カホ", "おやすみ。"));
            yield return UiStage.WaitForLayout();
            Assert.That(SpeechLines(), Is.EqualTo(new[] { "おやすみ。" }));
            Assert.That(stage.Root.Q(className: "scene-cover").Query(className: "speech-bubble").Descendents<VisualElement>().ToList().Select(part => part.pickingMode), Is.All.EqualTo(PickingMode.Ignore));

            cover.Say(null);
            Assert.That(SpeechLines(), Is.Empty);
            UiStage.Click(stage.Root.Q(className: "scene-cover"));
            Assert.That(skipped, Is.EqualTo(1));
        }

        private IReadOnlyList<string> SpeechLines() => stage.Root.Query<Label>(className: "speech-line").ToList().Select(label => label.text.Replace("<nobr>", "").Replace("</nobr>", "")).ToList();

        [UnityTest]
        public IEnumerator アルバムは新しい順に並び選ぶとセリフを読める()
        {
            pages.ShowAlbum();
            Assert.That(stage.ShownTexts().Any(text => text.Contains("まだ写真がありません")), Is.True);

            var first = HandOver("2026/12/01");
            HandOver("2026/12/02");
            pages.ShowAlbum();
            yield return UiStage.WaitForLayout();
            Assert.That(stage.Root.Query<Label>(className: "album-date").ToList().Select(label => label.text), Is.EqualTo(new[] { "2026/12/02", "2026/12/01" }));

            foreach (var photo in stage.Root.Query(className: "album-photo").ToList()) AssertHasPicture(photo);

            UiStage.Click(stage.Root.Query(className: "album-card").ToList()[1]);
            AssertHasPicture(stage.Root.Q(className: "story-photo"));
            Assert.That(stage.ShownTexts(), Is.SupersetOf(first.Speech).And.Contain("2026/12/01 に引き渡し"));

            yield return UiStage.WaitForLayout();
            UiStage.Click(CloseOf("story"));
            Assert.That(stage.ShownTexts(), Does.Contain("アルバム"), "閉じるとアルバムに戻る");
        }

        [UnityTest]
        public IEnumerator お礼と依頼が開く条件が分かり開くまでは選べない()
        {
            HandOver();
            session.ReceiveGifts();
            pages.ShowHome(true);
            yield return UiStage.WaitForLayout();
            Assert.That(TextsOf("haru"), Does.Contain("もらったお礼: 机"));
            Assert.That(TextsOf("mio"), Does.Contain("お礼: いす"));
            Assert.That(TextsOf("aoi"), Does.Contain("ミオさんに引き渡すと開きます").And.Contain("お礼: 本棚"));
            Assert.That(TextsOf("gen"), Does.Contain("ソウタさんとミオさんに引き渡すと開きます"));

            yield return ClickCard("aoi");
            Assert.That(stage.ShownTexts(), Does.Not.Contain(SampleRoom.Requests[3].Letter));

            HandOver(SampleRoom.Requests[2]);
            pages.ShowHome(true);
            yield return UiStage.WaitForLayout();
            Assert.That(TextsOf("gen"), Does.Contain("お礼: もう 1 つのいす"));
            yield return ClickCard("aoi");
            Assert.That(stage.ShownTexts(), Does.Contain(SampleRoom.Requests[3].Letter));
        }

        [Test]
        public void 引き渡した直後の一度だけお礼と開いた依頼を見せる()
        {
            HandOver();
            session.ReceiveGifts();
            var mio = SampleRoom.Requests[2];
            var entry = HandOver(mio);

            pages.ShowHandedOver(entry, true, session.ReceiveGifts());
            Assert.That(stage.ShownTexts(), Does.Contain("ミオさんのお礼: いす").And.Contain(mio.Gift.Words).And.Contain("新しい依頼が開きました: アオイさん、カホさんとリクさん"));

            pages.ShowHandedOver(HandOver(mio), true, session.ReceiveGifts());
            Assert.That(stage.Root.Query(className: "page-news").ToList(), Is.Empty);
        }

        [Test]
        public void 届いていたお礼は選ぶ画面で知らせる()
        {
            HandOver();

            pages.ShowHome(true, "", session.ReceiveGifts());
            Assert.That(stage.ShownTexts(), Does.Contain("ハルさんのお礼: 机"));

            pages.ShowHome(true);
            Assert.That(stage.Root.Query(className: "page-news").ToList(), Is.Empty);
        }

        [Test]
        public void 句読点は前の文字とかぎかっこは次の文字とつなぎ飾りの指定は読ませない()
        {
            Assert.That(UiParts.Prose("わあ、すごい！？ <b>大きい</b>。"), Is.EqualTo("わ<nobr>あ、</nobr>すご<nobr>い！？</nobr> ＜b>大きい＜/b<nobr>>。</nobr>"));
            Assert.That(UiParts.Prose("マオ「やった。」トメ「え。」"), Is.EqualTo("マオ<nobr>「や</nobr>っ<nobr>た。」</nobr>トメ<nobr>「え。」</nobr>"));
        }

        [UnityTest]
        public IEnumerator どの大きさの画面でもページの幅に収まる([ValueSource(typeof(UiStage), nameof(UiStage.Phones))] (Vector2Int Size, Vector4 Insets) phone)
        {
            stage.Resize(phone.Size);
            pages.Arrange(phone.Insets, phone.Size.x > phone.Size.y);
            var entry = HandOver();
            var arrival = new GiftArrival(SampleRoom.Requests.Where(request => request.Gift != null), SampleRoom.Requests, SampleRoom.Requests);
            pages.ShowHome(true, "お知らせ", arrival);
            yield return UiStage.WaitForLayout();
            AssertFits("home", phone);
            foreach (var request in SampleRoom.Requests.Where(request => session.WaitingFor(request).Count == 0))
            {
                yield return ClickCard(request.Id);
                yield return UiStage.WaitForLayout();
                AssertFits("letter", phone);
                UiStage.Click(CloseOf("letter"));
            }

            pages.ShowAlbum();
            yield return UiStage.WaitForLayout();
            AssertFits("album", phone);
            pages.ShowHandedOver(entry, false, session.ReceiveGifts());
            yield return UiStage.WaitForLayout();
            AssertFits("story", phone);
            Assert.That(stage.Root.Q("story").Q(className: "news-gift").worldBound.yMax, Is.LessThanOrEqualTo(phone.Size.y - phone.Insets.y), "一度しか出ないお礼は、送らなくても見える所に出す");
            var picture = stage.Root.Q(className: "story-photo").worldBound;
            Assert.That(picture.width / picture.height, Is.EqualTo((float)PhotoCard.Size.x / PhotoCard.Size.y).Within(0.01f), "写真の端が切れる");
            Assert.That(picture.xMin, Is.GreaterThanOrEqualTo(phone.Insets.x));
            Assert.That(picture.xMax, Is.LessThanOrEqualTo(phone.Size.x - phone.Insets.z));
            Assert.That(picture.height, Is.LessThan(phone.Size.y * 0.7f), "続きがあると分かるように、下のセリフを見せる");
        }

        [UnityTest]
        public IEnumerator つづきの手紙は届いてから先頭に並び希望を新しいものと前からのものに分ける()
        {
            pages.ShowHome(true);
            Assert.That(stage.Root.Q("home").Q(MioAgain.Id), Is.Null, "届くまで知らせない");

            foreach (var request in SampleRoom.Requests.Take(3)) HandOver(request);
            pages.ShowHome(true, "", session.ReceiveGifts());
            yield return UiStage.WaitForLayout();
            Assert.That(stage.ShownTexts(), Does.Contain("ミオさんから、つづきの手紙が届きました"));
            Assert.That(CardNames().First(), Is.EqualTo(MioAgain.Id));
            Assert.That(TextsOf(MioAgain.Id), Does.Contain("つづきの手紙"));

            yield return ClickCard(MioAgain.Id);
            yield return UiStage.WaitForLayout();
            var texts = stage.ShownTexts().ToList();
            var fresh = texts.IndexOf("新しい希望");
            var known = texts.IndexOf("前からの希望");
            Assert.That(fresh, Is.GreaterThan(0).And.LessThan(known));
            var before = SampleRoom.Requests[2].Wishes.Select(wish => wish.Id).ToList();
            foreach (var wish in MioAgain.Wishes)
            {
                var at = texts.FindIndex(text => text.Contains(wish.Text));
                Assert.That(at > known, Is.EqualTo(before.Contains(wish.Id)), wish.Text);
            }

            stage.Click("この部屋を飾る");
            Assert.That(picked, Is.EqualTo(new[] { MioAgain }));

            HandOver(MioAgain);
            pages.ShowHome(true);
            Assert.That(CardNames().First(), Is.EqualTo("haru"), "引き渡したら、元の並びに戻る");
        }

        [UnityTest]
        public IEnumerator つづきを引き渡すと前の部屋と見比べられどの画面にも収まる([ValueSource(typeof(UiStage), nameof(UiStage.Phones))] (Vector2Int Size, Vector4 Insets) phone)
        {
            stage.Resize(phone.Size);
            pages.Arrange(phone.Insets, phone.Size.x > phone.Size.y);
            foreach (var request in SampleRoom.Requests.Take(5)) HandOver(request);
            pages.ShowHome(true, "", session.ReceiveGifts());
            foreach (var request in SampleRoom.Requests.Skip(5))
            {
                yield return UiStage.WaitForLayout();
                yield return ClickCard(request.Id);
                yield return UiStage.WaitForLayout();
                AssertFits("letter", phone);
                UiStage.Click(CloseOf("letter"));
            }

            pages.ShowHandedOver(HandOver(MioAgain), true, session.ReceiveGifts());
            yield return UiStage.WaitForLayout();
            AssertFits("story", phone);
            Assert.That(stage.ShownTexts(), Does.Contain("前の部屋").And.Contain("今の部屋"));
            var pictures = stage.Root.Q("story").Query(className: "story-photo").ToList();
            Assert.That(pictures.Count, Is.EqualTo(2));
            foreach (var picture in pictures)
            {
                AssertHasPicture(picture);
                var bound = picture.worldBound;
                Assert.That(bound.width / bound.height, Is.EqualTo((float)PhotoCard.Size.x / PhotoCard.Size.y).Within(0.01f), "写真の端が切れる");
                Assert.That(bound.xMin, Is.GreaterThanOrEqualTo(phone.Insets.x));
                Assert.That(bound.xMax, Is.LessThanOrEqualTo(phone.Size.x - phone.Insets.z));
            }

            Assert.That(pictures[0].worldBound.Overlaps(pictures[1].worldBound), Is.False);
        }

        [Test]
        public void 前の部屋の写真が消えていたら今の部屋だけを見せる()
        {
            var before = HandOver(SampleRoom.Requests[2]);
            File.Delete(Path.Combine(folder, "album", before.Photo));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("写真を読めませんでした"));

            pages.ShowHandedOver(HandOver(MioAgain), true, session.ReceiveGifts());

            Assert.That(stage.Root.Q("story").Query(className: "story-photo").ToList().Count, Is.EqualTo(1));
            Assert.That(stage.ShownTexts(), Does.Not.Contain("前の部屋"));
        }

        private static ResidentRequest MioAgain => SampleRoom.Requests[5];

        private string[] CardNames() => stage.Root.Q("home").Query(className: "home-card").ToList().Select(card => card.name).ToArray();

        private static void AssertHasPicture(VisualElement element) => Assert.That(element.style.backgroundImage.value.texture, Is.Not.Null);

        private void AssertFits(string page, (Vector2Int Size, Vector4 Insets) phone)
        {
            var labels = stage.Root.Q(page).Query<Label>().ToList();
            Assert.That(labels, Is.Not.Empty);
            foreach (var label in labels)
            {
                Assert.That(label.worldBound.xMin, Is.GreaterThanOrEqualTo(phone.Insets.x), $"{page}: {label.text}");
                Assert.That(label.worldBound.xMax, Is.LessThanOrEqualTo(phone.Size.x - phone.Insets.z), $"{page}: {label.text}");
            }

            Assert.That(CloseOf(page).worldBound.yMin, Is.GreaterThanOrEqualTo(phone.Insets.w));
        }

        private AlbumEntry HandOver(string date = "2026/12/28") => session.HandOver(SampleRoom.ReadyForHaru, date, PlaySessionTests.Jpg(), out _);

        private AlbumEntry HandOver(ResidentRequest request)
        {
            session.SwitchTo(request, session.OpenCurrent(out _), out _);
            return HandOver();
        }

        /// <summary>指で送って、選ぶ画面のカードを押す。</summary>
        private IEnumerator ClickCard(string name)
        {
            var card = stage.Root.Q("home").Q(name);
            stage.Root.Q("home").Q<ScrollView>().ScrollTo(card);
            yield return UiStage.WaitForLayout();
            UiStage.Click(card);
        }

        private string[] TextsOf(string card) => stage.Root.Q("home").Q(card).Query<Label>().ToList().Select(label => label.text).ToArray();

        private VisualElement CloseOf(string page) => stage.Root.Q(page).Q(className: "decor-close");

        private void DeleteFolder()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}
