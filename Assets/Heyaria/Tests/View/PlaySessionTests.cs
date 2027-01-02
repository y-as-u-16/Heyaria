using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heyaria.View.Tests
{
    public class PlaySessionTests
    {
        private const string Today = "2026/12/28";
        private static readonly ResidentRequest Haru = SampleRoom.Requests[0];
        private static readonly ResidentRequest Sota = SampleRoom.Requests[1];
        private static readonly ResidentRequest Mio = SampleRoom.Requests[2];
        private static readonly ResidentRequest Aoi = SampleRoom.Requests[3];
        private static readonly ResidentRequest Gen = SampleRoom.Requests[4];
        private static readonly ResidentRequest MioAgain = SampleRoom.Requests[5];
        private static readonly ResidentRequest SotaAgain = SampleRoom.Requests[6];
        private static readonly ResidentRequest HaruAgain = SampleRoom.Requests[7];
        private static readonly ResidentRequest KahoAndRiku = SampleRoom.Requests[8];
        private static readonly ResidentRequest TomeAndMao = SampleRoom.Requests[9];

        private string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Application.temporaryCachePath, nameof(PlaySessionTests));
            DeleteFolder();
            Directory.CreateDirectory(folder);
        }

        [TearDown]
        public void DeleteFolder()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Test]
        public void 初めてなら自由な部屋の最初の配置で選んだあとは初めてではない()
        {
            var session = Start(out var layout);
            Assert.That(session.IsFirstTime, Is.True);
            Assert.That(session.IsRecordUnreadable, Is.False);
            Assert.That(session.Current, Is.Null);
            Assert.That(session.HasFreeRoom(session.Rooms[0]), Is.False);
            Assert.That(session.Peek(Haru), Is.Null);

            session.SwitchTo(null, layout, out _);

            Assert.That(Start(out _).IsFirstTime, Is.False);
        }

        [Test]
        public void 依頼が無かった前の版で飾った部屋は自由な部屋に残る()
        {
            var old = new RoomKeeper(Path.Combine(folder, "room.json"));
            var before = old.Load(Initial, SampleRoom.Catalog, SampleRoom.Styles, out _);
            old.Keep(before.Move("bed-1", new GridPoint(1, 2)));

            var session = Start(out var layout);

            Assert.That(session.IsFirstTime, Is.True, "新しく増えた依頼を知らせる");
            Assert.That(session.HasFreeRoom(session.Rooms[0]), Is.True);
            Assert.That(layout.Get("bed-1").Position, Is.EqualTo(new GridPoint(1, 2)));
        }

        [Test]
        public void 部屋を行き来しても互いに上書きせず続きから始まる()
        {
            var session = Start(out var free);
            free = free.Move("bed-1", new GridPoint(1, 2));

            var haru = session.SwitchTo(Haru, free, out _);
            Assert.That(haru.Get("bed-1").Position, Is.EqualTo(Initial.Get("bed-1").Position), "依頼は最初の配置から");
            haru = haru.Move("bed-1", new GridPoint(2, 3));
            session.Keep(haru);
            var sota = session.SwitchTo(Sota, haru, out _);
            session.Keep(sota.Move("bed-1", new GridPoint(10, 8)));

            var restarted = Start(out var layout);
            Assert.That(restarted.Current, Is.SameAs(Sota));
            Assert.That(layout.Get("bed-1").Position, Is.EqualTo(new GridPoint(10, 8)));
            Assert.That(restarted.Peek(Haru).Get("bed-1").Position, Is.EqualTo(new GridPoint(2, 3)));
            Assert.That(restarted.SwitchTo(null, layout, out _).Get("bed-1").Position, Is.EqualTo(new GridPoint(1, 2)));
        }

        [Test]
        public void 依頼は似合う雰囲気で始まる()
        {
            var session = Start(out var layout);

            foreach (var request in SampleRoom.Requests.Where(request => request.Continues == null))
            {
                layout = session.SwitchTo(request, layout, out _);

                Assert.That(layout.Style.Id, Is.EqualTo(request.StyleId), request.Id);
                Assert.That(session.StartStyleOf(request).Id, Is.EqualTo(request.StyleId));
            }

            Assert.That(session.SwitchTo(null, layout, out _).Style, Is.SameAs(SampleRoom.Styles[0]), "自由に飾る部屋は変えない");
        }

        [TestCase("nordic", "nordic")]
        [TestCase("classic", "classic")]
        [TestCase(null, "nordic")]
        public void 飾りかけの部屋の雰囲気は始まりの雰囲気に変わらない(string saved, string expected)
        {
            var text = RoomSave.ToJson(Initial.Move("bed-1", new GridPoint(2, 3)).WithStyle(SampleRoom.Styles[0]));
            text = saved == null ? text.Replace(",\"style\":\"nordic\"", "") : saved == "classic" ? text.Replace("nordic", saved) : text;
            Assert.That(text.Contains("style"), Is.EqualTo(saved != null));
            File.WriteAllText(Path.Combine(folder, "request-sota.json"), text);

            var session = Start(out var layout);

            Assert.That(Sota.StyleId, Is.EqualTo("hotel"));
            Assert.That(session.SwitchTo(Sota, layout, out _).Style.Id, Is.EqualTo(expected));
        }

        [Test]
        public void 前の版のデータは最初の間取りとしてそのまま開く()
        {
            var old = new RoomKeeper(Path.Combine(folder, "room.json"));
            old.Keep(old.Load(Initial, SampleRoom.Catalog, SampleRoom.Styles, out _).Move("bed-1", new GridPoint(1, 2)));
            var haru = new RoomKeeper(Path.Combine(folder, "request-haru.json"));
            haru.Keep(haru.Load(Initial, SampleRoom.Catalog, SampleRoom.Styles, out _).Move("bed-1", new GridPoint(2, 3)));
            File.WriteAllText(Path.Combine(folder, "play.json"), "{\"version\":1,\"album\":[]}");

            var session = Start(out var layout);

            Assert.That(session.IsRecordUnreadable, Is.False);
            Assert.That(layout.Room.Id, Is.EqualTo("1ldk-a"));
            Assert.That(layout.Get("bed-1").Position, Is.EqualTo(new GridPoint(1, 2)));
            Assert.That(session.SwitchTo(Haru, layout, out _).Get("bed-1").Position, Is.EqualTo(new GridPoint(2, 3)));
        }

        [Test]
        public void 自由に飾る間取りを替えても互いに上書きせず続きから始まる()
        {
            var session = Start(out var first);
            first = first.Move("bed-1", new GridPoint(1, 2));
            var other = session.Rooms[1];

            var second = session.SwitchTo(null, other, first, out _);
            Assert.That(second.Room, Is.SameAs(other));
            Assert.That(session.StartOfCurrent.Room, Is.SameAs(other));
            Assert.That(session.HasFreeRoom(other), Is.False, "開いただけでは、手を付けたことにしない");
            var moved = second.Move("sofa-1", second.Get("sofa-1").Position.Offset(0, 1));
            session.Keep(moved);

            var restarted = Start(out var layout);
            Assert.That(restarted.FreeRoom.Id, Is.EqualTo("1ldk-b"));
            Assert.That(layout.Get("sofa-1").Position, Is.EqualTo(moved.Get("sofa-1").Position));
            Assert.That(restarted.HasFreeRoom(restarted.Rooms[1]), Is.True);
            Assert.That(restarted.SwitchTo(null, restarted.Rooms[0], layout, out _).Get("bed-1").Position, Is.EqualTo(new GridPoint(1, 2)));
            Assert.That(Start(out _).FreeRoom.Id, Is.EqualTo("1ldk-a"));
        }

        [Test]
        public void 二人の依頼は自分の間取りで開き引き渡すとだれの希望かが残る()
        {
            var session = Start(out var free);
            var layout = session.SwitchTo(KahoAndRiku, free, out _);
            Assert.That(layout.Room.Id, Is.EqualTo("1ldk-b"));
            var moved = layout.Move("table-1", layout.Get("table-1").Position.Offset(0, 1));
            session.Keep(moved);

            var restarted = Start(out var reopened);
            Assert.That(restarted.Current, Is.SameAs(KahoAndRiku));
            Assert.That(reopened.Room.Id, Is.EqualTo("1ldk-b"));
            Assert.That(reopened.Get("table-1").Position, Is.EqualTo(moved.Get("table-1").Position));

            var entry = restarted.HandOver(reopened, Today, Jpg(), out var isKept);
            Assert.That(isKept, Is.True);
            Assert.That(entry.GrantedWishes, Has.Some.StartsWith("カホ: "));
            Assert.That(Start(out _).Album.Single().GrantedWishes, Is.EqualTo(entry.GrantedWishes));
        }

        [Test]
        public void 依頼を飾っても自由に飾る間取りは変わらない()
        {
            var session = Start(out var layout);
            layout = session.SwitchTo(null, session.Rooms[1], layout, out _);

            var haru = session.SwitchTo(Haru, layout, out _);

            Assert.That(haru.Room.Id, Is.EqualTo("1ldk-a"));
            Assert.That(session.IsAt(null, session.Rooms[1]), Is.False);
            Assert.That(session.IsAt(Haru, session.Rooms[0]), Is.True);
            Assert.That(Start(out _).FreeRoom.Id, Is.EqualTo("1ldk-b"));
        }

        [Test]
        public void 無くなった間取りの記録なら最初の間取りで始める()
        {
            File.WriteAllText(Path.Combine(folder, "play.json"), "{\"version\":1,\"album\":[],\"freeRoom\":\"gone\"}");

            var session = Start(out var layout);

            Assert.That(session.IsRecordUnreadable, Is.False);
            Assert.That(layout.Room.Id, Is.EqualTo("1ldk-a"));
        }

        [Test]
        public void 同じ部屋を選び直しても保存できていない変更を失わない()
        {
            var session = Start(out var layout);
            session.SwitchTo(Haru, layout, out _);
            Directory.CreateDirectory(Path.Combine(folder, "request-haru.json"));
            var failures = 0;
            session.SaveFailed += () => failures++;
            var moved = layout.Move("bed-1", new GridPoint(1, 2));
            LogAssert.Expect(LogType.Warning, new Regex("部屋を保存できませんでした"));

            Assert.That(session.SwitchTo(Haru, moved, out var isUnreadable), Is.SameAs(moved));
            Assert.That(isUnreadable, Is.False);
            Assert.That(failures, Is.EqualTo(1));
        }

        [Test]
        public void 保存できていない変更は別の部屋に移って戻っても失わず保存できるようになれば残る()
        {
            var session = Start(out var free);
            var haru = session.SwitchTo(Haru, free, out _);
            var blocker = Path.Combine(folder, "request-haru.json.new");
            Directory.CreateDirectory(blocker);
            LogAssert.Expect(LogType.Warning, new Regex("部屋を保存できませんでした"));
            LogAssert.Expect(LogType.Warning, new Regex("部屋を保存できませんでした"));
            var moved = haru.Move("bed-1", new GridPoint(2, 3));

            session.SwitchTo(Sota, moved, out _);
            Assert.That(session.Peek(Haru), Is.SameAs(moved));
            Directory.Delete(blocker);
            var back = session.SwitchTo(Haru, session.OpenCurrent(out _), out _);
            Assert.That(back.Get("bed-1").Position, Is.EqualTo(new GridPoint(2, 3)));
            session.SwitchTo(null, back, out _);

            Assert.That(Start(out _).Peek(Haru).Get("bed-1").Position, Is.EqualTo(new GridPoint(2, 3)));
        }

        [Test]
        public void 引き渡すとセリフと写真がアルバムに残り部屋は続けて飾れる()
        {
            var session = Start(out var layout);
            session.SwitchTo(Haru, layout, out _);

            var entry = session.HandOver(SampleRoom.ReadyForHaru, Today, Jpg(), out var isKept);
            session.HandOver(SampleRoom.ReadyForHaru, Today, Jpg(), out _);

            Assert.That(isKept, Is.True);
            Assert.That(entry.GrantedWishes, Is.EqualTo(Haru.Wishes.Take(2).Select(wish => wish.Text)));
            Assert.That(entry.Speech, Is.EqualTo(Haru.SpeechFor(SampleRoom.ReadyForHaru)));
            var restarted = Start(out _);
            Assert.That(restarted.Current, Is.SameAs(restarted.Requests[0]));
            Assert.That(restarted.HasHandedOver(Haru), Is.True);
            Assert.That(restarted.HasHandedOver(Sota), Is.False);
            Assert.That(restarted.Album.Select(each => each.Photo).Distinct().Count(), Is.EqualTo(2), "前の写真を上書きしない");
            AssertPhoto(restarted, restarted.Album[0]);
        }

        [Test]
        public void 写真が無くてもセリフの記録は残り残せなかったと分かる()
        {
            var session = Start(out var layout);
            session.SwitchTo(Haru, layout, out _);

            var entry = session.HandOver(SampleRoom.ReadyForHaru, Today, null, out var isKept);

            Assert.That(isKept, Is.False);
            Assert.That(entry.Photo, Is.Null);
            Assert.That(session.LoadPhoto(entry, 100), Is.Null);
            Assert.That(Start(out _).HasHandedOver(Haru), Is.True);
        }

        [Test]
        public void 写真を書き込めなければ残せなかったと分かる()
        {
            var session = Start(out var layout);
            session.SwitchTo(Haru, layout, out _);
            File.WriteAllText(Path.Combine(folder, "album"), "フォルダを作れなくする");
            LogAssert.Expect(LogType.Warning, new Regex("写真を保存できませんでした"));

            var entry = session.HandOver(SampleRoom.ReadyForHaru, Today, Jpg(), out var isKept);

            Assert.That(isKept, Is.False);
            Assert.That(entry.Photo, Is.Null);
        }

        [Test]
        public void 壊れた記録は写しを残し飾った部屋は選び直せる()
        {
            var session = Start(out var layout);
            var haru = session.SwitchTo(Haru, layout, out _);
            session.Keep(haru.Move("bed-1", new GridPoint(2, 3)));
            var record = Path.Combine(folder, "play.json");
            File.WriteAllText(record, "{ 壊れた");
            LogAssert.Expect(LogType.Warning, new Regex("遊びの記録を読めませんでした"));

            var restarted = Start(out _);

            Assert.That(restarted.IsRecordUnreadable, Is.True);
            Assert.That(restarted.Current, Is.Null);
            Assert.That(File.ReadAllText(record + ".broken"), Is.EqualTo("{ 壊れた"));
            Assert.That(restarted.Peek(Haru).Get("bed-1").Position, Is.EqualTo(new GridPoint(2, 3)));
        }

        [Test]
        public void 写真が消えていたり壊れていたりしても開ける()
        {
            var session = Start(out var layout);
            session.SwitchTo(Haru, layout, out _);
            var entry = session.HandOver(SampleRoom.ReadyForHaru, Today, Jpg(), out _);
            var path = Path.Combine(folder, "album", entry.Photo);

            File.WriteAllText(path, "写真ではない");
            Assert.That(session.LoadPhoto(entry, 100), Is.Null);

            File.Delete(path);
            LogAssert.Expect(LogType.Warning, new Regex("写真を読めませんでした"));
            Assert.That(session.LoadPhoto(entry, 100), Is.Null);
        }

        [Test]
        public void 引き渡すとお礼の家具が使えるようになり二度は届かない()
        {
            var session = Start(out var layout);
            Assert.That(session.LimitOf(Desk), Is.Zero);
            Assert.That(session.ReceiveGifts().IsEmpty, Is.True);

            HandOver(session, Haru, layout);
            var arrival = session.ReceiveGifts();

            Assert.That(arrival.Givers, Is.EqualTo(new[] { Haru }));
            Assert.That(arrival.Opened, Is.EqualTo(new[] { TomeAndMao }));
            Assert.That(session.LimitOf(Desk), Is.EqualTo(1));
            HandOver(session, Haru, layout);
            Assert.That(session.ReceiveGifts().IsEmpty, Is.True, "引き渡し直しても増えない");
            Assert.That(session.LimitOf(Desk), Is.EqualTo(1));
            var restarted = Start(out _);
            Assert.That(restarted.ReceiveGifts().IsEmpty, Is.True, "開き直しても、もう知らせない");
            Assert.That(restarted.LimitOf(Desk), Is.EqualTo(1));
        }

        [Test]
        public void 条件の二人に引き渡すと新しい依頼が開く()
        {
            var session = Start(out var layout);
            Assert.That(session.Requests.Where(request => session.WaitingFor(request).Count == 0), Is.EqualTo(new[] { Haru, Sota, Mio }));

            HandOver(session, Haru, layout);
            session.ReceiveGifts();
            Assert.That(session.WaitingFor(Aoi), Is.EqualTo(new[] { Mio }));

            HandOver(session, Mio, layout);
            Assert.That(session.ReceiveGifts().Opened, Is.EqualTo(new[] { Aoi, KahoAndRiku }));
            Assert.That(session.WaitingFor(Aoi), Is.Empty);
            Assert.That(session.WaitingFor(Gen), Is.EqualTo(new[] { Sota }));
        }

        [Test]
        public void 前の版で引き渡してあればお礼も新しい依頼もまとめて届く()
        {
            const string entry = "{\"request\":\"{0}\",\"name\":\"名前\",\"title\":\"題\",\"date\":\"2026/12/01\",\"wishes\":[],\"speech\":[\"ありがとう\"]}";
            var album = string.Join(",", new[] { "haru", "sota", "mio" }.Select(id => entry.Replace("{0}", id)));
            File.WriteAllText(Path.Combine(folder, "play.json"), $"{{\"version\":1,\"album\":[{album}],\"request\":\"mio\"}}");

            var session = Start(out _);
            var arrival = session.ReceiveGifts();

            Assert.That(session.IsRecordUnreadable, Is.False);
            Assert.That(session.Current, Is.SameAs(Mio));
            Assert.That(session.Album.Count, Is.EqualTo(3));
            Assert.That(arrival.Givers, Is.EqualTo(new[] { Haru, Sota, Mio }));
            Assert.That(arrival.Opened, Is.EqualTo(new[] { Aoi, Gen, KahoAndRiku, TomeAndMao }));
            Assert.That(new[] { Haru, Sota, Mio }.Select(request => session.LimitOf(request.Gift.Furniture)), Is.All.EqualTo(1));
        }

        [Test]
        public void お礼を知らせる前に閉じても次に開いたときに届く()
        {
            var session = Start(out var layout);
            HandOver(session, Haru, layout);

            Assert.That(Start(out _).ReceiveGifts().Givers, Is.EqualTo(new[] { Haru }));
        }

        [Test]
        public void 記録が壊れても部屋に置いたお礼の家具と飾りかけの新しい依頼は残る()
        {
            var session = Start(out var layout);
            HandOver(session, Haru, layout);
            HandOver(session, Mio, layout);
            var aoi = session.SwitchTo(Aoi, layout, out _);
            session.Keep(AccessoryRules.Add(aoi, Desk, new GridPoint(8, 9)).Layout);
            File.WriteAllText(Path.Combine(folder, "play.json"), "{ 壊れた");
            LogAssert.Expect(LogType.Warning, new Regex("遊びの記録を読めませんでした"));

            var restarted = Start(out _);

            Assert.That(restarted.LimitOf(Desk), Is.Zero);
            Assert.That(restarted.WaitingFor(Aoi), Is.Empty);
            Assert.That(restarted.WaitingFor(Gen), Is.Not.Empty);
            Assert.That(AccessoryRules.CountOf(restarted.Peek(Aoi), Desk), Is.EqualTo(1));
        }

        [Test]
        public void つづきの依頼は引き渡した部屋から始まり前の部屋を飾り直しても変わらない()
        {
            var session = Start(out var layout);
            var handed = HandOverAll(session, layout);
            var redone = session.SwitchTo(Haru, handed, out _).Move("bed-1", new GridPoint(2, 3));
            Assert.That(session.Peek(HaruAgain), Is.Null, "まだ手を付けていない");

            var again = session.SwitchTo(HaruAgain, redone, out _);

            Assert.That(PositionsIn(again), Is.EqualTo(PositionsIn(handed)));
            Assert.That(PositionsIn(session.StartOfCurrent), Is.EqualTo(PositionsIn(handed)));
            Assert.That(session.Peek(Haru).Get("bed-1").Position, Is.EqualTo(new GridPoint(2, 3)), "前の部屋はそのまま");
        }

        [Test]
        public void つづきを始めたあとで前の部屋を引き渡し直しても始まりの配置は変わらない()
        {
            var session = Start(out var layout);
            var handed = HandOverAll(session, layout);
            session.SwitchTo(HaruAgain, handed, out _);

            session.SwitchTo(Haru, session.StartOfCurrent, out _);
            session.HandOver(Initial, Today, Jpg(), out _);

            var restarted = Start(out var current);
            restarted.SwitchTo(HaruAgain, current, out _);
            Assert.That(PositionsIn(restarted.StartOfCurrent), Is.EqualTo(PositionsIn(handed)));
        }

        [Test]
        public void 始める前に引き渡し直せば新しい部屋から始まる()
        {
            var session = Start(out var layout);
            HandOverAll(session, layout);
            var moved = SampleRoom.ReadyForHaru.WithStyle(SampleRoom.Styles[1]);
            HandOver(session, Haru, moved);

            Assert.That(session.SwitchTo(HaruAgain, moved, out _).Style.Id, Is.EqualTo(SampleRoom.Styles[1].Id));
        }

        [Test]
        public void つづきを引き渡しても前の部屋と写真と記録が残る()
        {
            var session = Start(out var layout);
            var handed = HandOverAll(session, layout);
            session.Keep(handed);
            var before = session.Album.Single(entry => entry.RequestId == Haru.Id);
            var again = session.SwitchTo(HaruAgain, handed, out _);

            var after = session.HandOver(again, Today, Jpg(), out var isKept);

            Assert.That(isKept, Is.True);
            var restarted = Start(out _);
            Assert.That(restarted.HasHandedOver(Haru) && restarted.HasHandedOver(HaruAgain), Is.True);
            Assert.That(restarted.Album.Select(entry => entry.Photo), Is.SupersetOf(new[] { before.Photo, after.Photo }));
            Assert.That(restarted.Album.Select(entry => entry.Photo), Is.Unique);
            AssertPhoto(restarted, restarted.Album.Single(entry => entry.Photo == before.Photo));
            Assert.That(restarted.Peek(Haru), Is.Not.Null);
            Assert.That(session.EarlierOf(after), Is.SameAs(before));
            Assert.That(session.EarlierOf(before), Is.Null);

            session.SwitchTo(Haru, again, out _);
            session.HandOver(handed, Today, Jpg(), out _);
            Assert.That(session.EarlierOf(after), Is.SameAs(before), "あとから引き渡し直した部屋とは見比べない");
        }

        [Test]
        public void 残した所と変えた所でセリフが変わる()
        {
            var session = Start(out var layout);
            var handed = HandOverAll(session, layout);
            var again = session.SwitchTo(HaruAgain, handed, out _);

            var entry = session.HandOver(again, Today, Jpg(), out _);

            Assert.That(entry.Speech, Is.EqualTo(HaruAgain.SpeechFor(again, handed)));
            Assert.That(entry.Speech, Is.Not.EqualTo(HaruAgain.SpeechFor(again)));
        }

        [Test]
        public void つづきの手紙は条件がそろうと一度だけ届く()
        {
            var session = Start(out var layout);
            foreach (var request in new[] { Haru, Sota, Mio }) HandOver(session, request, layout);

            Assert.That(session.ReceiveGifts().Letters, Is.EqualTo(new[] { MioAgain }));
            Assert.That(session.ReceiveGifts().IsEmpty, Is.True);
            HandOver(session, Aoi, layout);
            HandOver(session, Gen, layout);
            Assert.That(session.ReceiveGifts().Letters, Is.EqualTo(new[] { SotaAgain, HaruAgain }));
            Assert.That(Start(out _).ReceiveGifts().IsEmpty, Is.True, "開き直しても、もう知らせない");
        }

        [Test]
        public void 五人とも引き渡しずみの前の版でも手紙が届き飾っていた部屋から始まる()
        {
            const string entry = "{\"request\":\"{0}\",\"name\":\"名前\",\"title\":\"題\",\"date\":\"2026/12/01\",\"wishes\":[],\"speech\":[\"ありがとう\"]}";
            var ids = new[] { "haru", "sota", "mio", "aoi", "gen" };
            var received = string.Join(",", ids.Select(id => $"\"{id}\""));
            File.WriteAllText(Path.Combine(folder, "play.json"), $"{{\"version\":1,\"album\":[{string.Join(",", ids.Select(id => entry.Replace("{0}", id)))}],\"received\":[{received}]}}");
            File.WriteAllText(Path.Combine(folder, "request-haru.json"), RoomSave.ToJson(Ready));

            var session = Start(out var layout);
            var arrival = session.ReceiveGifts();

            Assert.That(session.IsRecordUnreadable, Is.False);
            Assert.That(arrival.Letters, Is.EqualTo(new[] { MioAgain, SotaAgain, HaruAgain }));
            Assert.That(arrival.IsEmpty, Is.False, "手紙だけでも知らせる");
            Assert.That(arrival.Givers, Is.Empty);
            Assert.That(PositionsIn(session.SwitchTo(HaruAgain, layout, out _)), Is.EqualTo(PositionsIn(Ready)));
        }

        [Test]
        public void 引き渡した部屋の写しが壊れていたら飾っていた部屋から始まる()
        {
            var session = Start(out var layout);
            var handed = HandOverAll(session, layout);
            session.SwitchTo(Haru, handed, out _);
            session.Keep(Ready.Move("bed-1", new GridPoint(2, 3)));
            File.WriteAllText(Path.Combine(folder, "handed-haru.json"), "{ 壊れた");
            LogAssert.Expect(LogType.Warning, new Regex("保存した部屋を読めませんでした"));

            var again = session.SwitchTo(HaruAgain, session.Peek(Haru), out var isUnreadable);

            Assert.That(isUnreadable, Is.False);
            Assert.That(again.Get("bed-1").Position, Is.EqualTo(new GridPoint(2, 3)));
        }

        [Test]
        public void 引き渡した部屋の写しを残せなければ分かる()
        {
            var session = Start(out var layout);
            session.SwitchTo(Haru, layout, out _);
            Directory.CreateDirectory(Path.Combine(folder, "handed-haru.json.new"));
            LogAssert.Expect(LogType.Warning, new Regex("部屋を保存できませんでした"));

            session.HandOver(Ready, Today, Jpg(), out var isKept);

            Assert.That(isKept, Is.False);
            Assert.That(session.HasHandedOver(Haru), Is.True);
        }

        [Test]
        public void 始まりの配置を残せなければ知らせ次に開いたときに残す()
        {
            var session = Start(out var layout);
            var handed = HandOverAll(session, layout);
            var blocker = Path.Combine(folder, "start-haru-2.json.new");
            Directory.CreateDirectory(blocker);
            var failures = 0;
            session.SaveFailed += () => failures++;
            LogAssert.Expect(LogType.Warning, new Regex("部屋を保存できませんでした"));

            var again = session.SwitchTo(HaruAgain, handed, out _);

            Assert.That(failures, Is.EqualTo(1));
            Assert.That(PositionsIn(again), Is.EqualTo(PositionsIn(handed)));
            Directory.Delete(blocker);
            session.SwitchTo(Haru, again.Move("bed-1", new GridPoint(2, 3)), out _);
            session.SwitchTo(HaruAgain, handed, out _);
            Assert.That(File.Exists(Path.Combine(folder, "start-haru-2.json")), Is.True);
            Assert.That(failures, Is.EqualTo(1));
        }

        [Test]
        public void 飾りかけのつづきは続きから始まる()
        {
            var session = Start(out var layout);
            var again = session.SwitchTo(HaruAgain, HandOverAll(session, layout), out _);
            session.Keep(again.Move("bed-1", new GridPoint(2, 3)));

            var restarted = Start(out var current);

            Assert.That(restarted.Current, Is.SameAs(HaruAgain));
            Assert.That(current.Get("bed-1").Position, Is.EqualTo(new GridPoint(2, 3)));
            Assert.That(PositionsIn(restarted.StartOfCurrent), Is.EqualTo(PositionsIn(Ready)));
        }

        private static RoomLayout Ready => SampleRoom.ReadyForHaru.WithStyle(SampleRoom.Styles[0]);

        /// <returns>引き渡した配置。</returns>
        private static RoomLayout HandOverAll(PlaySession session, RoomLayout layout)
        {
            var current = layout;
            foreach (var request in SampleRoom.Requests.Where(request => request.Continues == null))
            {
                session.SwitchTo(request, current, out _);
                session.HandOver(Ready, Today, Jpg(), out _);
                current = Ready;
            }

            return current;
        }

        private static string[] PositionsIn(RoomLayout layout) => layout.Placements.Select(placed => $"{placed.Id} {placed.Position.X},{placed.Position.Y} {placed.Rotation}").ToArray();

        private static Furniture Desk => Haru.Gift.Furniture;

        private static void HandOver(PlaySession session, ResidentRequest request, RoomLayout layout)
        {
            session.SwitchTo(request, layout, out _);
            session.HandOver(layout, Today, Jpg(), out _);
        }

        private static RoomLayout Initial => SampleRoom.Layout.WithStyle(SampleRoom.Styles[0]);

        internal static byte[] Jpg()
        {
            var texture = new Texture2D(8, 10, TextureFormat.RGB24, false);
            var jpg = texture.EncodeToJPG();
            Object.DestroyImmediate(texture);
            return jpg;
        }

        private static void AssertPhoto(PlaySession session, AlbumEntry entry)
        {
            var photo = session.LoadPhoto(entry, 100);
            Assert.That(new Vector2Int(photo.width, photo.height), Is.EqualTo(new Vector2Int(100, 125)));
            Object.DestroyImmediate(photo);
        }

        private static readonly RoomLayout InitialB = SampleRoom.LayoutB.WithStyle(SampleRoom.Styles[0]);

        private PlaySession Start(out RoomLayout layout)
        {
            var session = new PlaySession(folder, new[] { Initial, InitialB }, SampleRoom.Catalog, SampleRoom.Styles, SampleRoom.Requests);
            layout = session.OpenCurrent(out _);
            return session;
        }
    }
}
