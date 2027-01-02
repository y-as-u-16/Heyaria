using System.Linq;
using NUnit.Framework;

namespace Heyaria.Rules.Tests
{
    public class PlayRecordTests
    {
        private static readonly AlbumEntry Entry = new AlbumEntry("haru", "ハルさん", "窓の部屋", "2026/12/29", "haru-1.jpg", new[] { "窓が見える" }, new[] { "わあ", "ありがとう" });

        [Test]
        public void 飾っている依頼とアルバムが保存して戻る()
        {
            var record = PlayRecord.FromJson(PlayRecord.Empty.Playing("sota").Add(Entry).ToJson());

            Assert.That(record.RequestId, Is.EqualTo("sota"));
            var entry = record.Album.Single();
            Assert.That(new[] { entry.RequestId, entry.Name, entry.Title, entry.Date, entry.Photo }, Is.EqualTo(new[] { "haru", "ハルさん", "窓の部屋", "2026/12/29", "haru-1.jpg" }));
            Assert.That(entry.GrantedWishes, Is.EqualTo(new[] { "窓が見える" }));
            Assert.That(entry.Speech, Is.EqualTo(new[] { "わあ", "ありがとう" }));
        }

        [Test]
        public void 自由に飾っていることと写真が無いことも戻る()
        {
            var withoutPhoto = new AlbumEntry("mio", "ミオさん", "ヨガの部屋", "2026/12/29", null, new string[0], new string[0]);

            var record = PlayRecord.FromJson(PlayRecord.Empty.Add(withoutPhoto).ToJson());

            Assert.That(record.RequestId, Is.Null);
            Assert.That(record.Album.Single().Photo, Is.Null);
        }

        [Test]
        public void 自由に飾る間取りは依頼を飾っても残り保存して戻る()
        {
            var record = PlayRecord.FromJson(PlayRecord.Empty.PlayingFreely("1ldk-b").Playing("sota").Add(Entry).Receive(new[] { "haru" }).AnnounceLetters(new[] { "mio-2" }).ToJson());

            Assert.That(record.RequestId, Is.EqualTo("sota"));
            Assert.That(record.FreeRoomId, Is.EqualTo("1ldk-b"));
            Assert.That(PlayRecord.FromJson(record.PlayingFreely(null).ToJson()).FreeRoomId, Is.Null);
            Assert.That(PlayRecord.FromJson("{\"version\":1,\"album\":[]}").FreeRoomId, Is.Null, "前の版の記録");
        }

        [Test]
        public void 引き渡した人だけが済みになり元の記録は変わらない()
        {
            var before = PlayRecord.Empty;

            var after = before.Playing("haru").Add(Entry);

            Assert.That(after.HasHandedOver("haru"), Is.True);
            Assert.That(after.HasHandedOver("sota"), Is.False);
            Assert.That(before.Album, Is.Empty);
        }

        [Test]
        public void 写真を残せずにやり直すと写真のある記録だけになる()
        {
            var failed = new AlbumEntry("haru", "ハルさん", "窓の部屋", "2026/12/29", null, new string[0], new string[0]);
            var other = new AlbumEntry("mio", "ミオさん", "ヨガの部屋", "2026/12/29", null, new string[0], new string[0]);

            var record = PlayRecord.Empty.Add(Entry).Add(failed).Add(other).Add(Entry);

            Assert.That(record.Album, Is.EqualTo(new[] { Entry, other, Entry }));
            Assert.That(PlayRecord.Empty.Add(Entry).Add(failed).Album, Is.EqualTo(new[] { Entry, failed }), "セリフは残す");
        }

        [Test]
        public void お礼を受け取った人が保存して戻り重ねて残さない()
        {
            var record = PlayRecord.FromJson(PlayRecord.Empty.Receive(new[] { "haru" }).Playing("sota").Add(Entry).ToJson());

            Assert.That(record.ReceivedFrom, Is.EqualTo(new[] { "haru" }));
            Assert.That(record.Receive(new[] { "haru", "mio" }).ReceivedFrom, Is.EqualTo(new[] { "haru", "mio" }));
        }

        [Test]
        public void お礼が無かった前の版の記録はまだ受け取っていないことになる()
        {
            const string old = "{\"version\":1,\"album\":[{\"request\":\"haru\",\"name\":\"ハルさん\",\"title\":\"窓の部屋\",\"date\":\"2026/12/28\",\"wishes\":[],\"speech\":[],\"photo\":\"haru-1.jpg\"}],\"request\":\"haru\"}";

            var record = PlayRecord.FromJson(old);

            Assert.That(record.HasHandedOver("haru"), Is.True);
            Assert.That(record.ReceivedFrom, Is.Empty);
        }

        [Test]
        public void 知らせたつづきの手紙が保存して戻り重ねて残さない()
        {
            var record = PlayRecord.FromJson(PlayRecord.Empty.AnnounceLetters(new[] { "mio-2" }).Receive(new[] { "haru" }).Playing("sota").Add(Entry).ToJson());

            Assert.That(record.AnnouncedLetters, Is.EqualTo(new[] { "mio-2" }));
            Assert.That(record.AnnounceLetters(new[] { "mio-2", "haru-2" }).AnnouncedLetters, Is.EqualTo(new[] { "mio-2", "haru-2" }));
        }

        [Test]
        public void つづきの手紙が無かった前の版の記録はまだ知らせていないことになる()
        {
            var record = PlayRecord.FromJson("{\"version\":1,\"album\":[],\"received\":[\"haru\"]}");

            Assert.That(record.ReceivedFrom, Is.EqualTo(new[] { "haru" }));
            Assert.That(record.AnnouncedLetters, Is.Empty);
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("{\"version\":1,\"album\":[],\"received\":3}")]
        [TestCase("{\"version\":1,\"album\":[],\"letters\":3}")]
        [TestCase("{\"album\":[]}")]
        [TestCase("{\"version\":2,\"album\":[]}")]
        [TestCase("{\"version\":1}")]
        [TestCase("{\"version\":1,\"album\":[{}]}")]
        [TestCase("{\"version\":1,\"album\":[],\"request\":3}")]
        public void 壊れた記録は断る(string json)
        {
            Assert.Throws<RoomDataException>(() => PlayRecord.FromJson(json));
        }

        [TestCase("../room.json")]
        [TestCase("/tmp/a.jpg")]
        [TestCase("a.jpg\n")]
        public void 別の場所を指す写真の名前は断る(string photo)
        {
            var json = PlayRecord.Empty.Add(Entry).ToJson().Replace("haru-1.jpg", photo.Replace("\n", "\\n"));

            Assert.Throws<RoomDataException>(() => PlayRecord.FromJson(json));
        }
    }
}
