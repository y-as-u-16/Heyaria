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
            Assert.That(session.HasFreeRoom, Is.False);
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
            Assert.That(session.HasFreeRoom, Is.True);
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

        private PlaySession Start(out RoomLayout layout)
        {
            var session = new PlaySession(folder, Initial, SampleRoom.Catalog, SampleRoom.Styles, SampleRoom.Requests);
            layout = session.OpenCurrent(out _);
            return session;
        }
    }
}
