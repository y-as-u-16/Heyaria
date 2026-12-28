using System.IO;
using System.Text.RegularExpressions;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heyaria.View.Tests
{
    public class RoomKeeperTests
    {
        private string folder;
        private string path;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Application.temporaryCachePath, nameof(RoomKeeperTests));
            path = Path.Combine(folder, "room.json");
            DeleteFolder();
            Directory.CreateDirectory(folder);
        }

        [TearDown]
        public void DeleteFolder()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Test]
        public void 保存していなければ最初の配置から始まり知らせない()
        {
            var initial = SampleRoom.Layout;

            Assert.That(Load(new RoomKeeper(path), initial, out var isUnreadable), Is.SameAs(initial));
            Assert.That(isUnreadable, Is.False);
        }

        [Test]
        public void 保存すると開き直しても続きから始まる()
        {
            var keeper = new RoomKeeper(path);
            var layout = Load(keeper, SampleRoom.Layout, out _);
            keeper.Keep(layout.Move("bed-1", new GridPoint(1, 2)));
            keeper.Keep(layout.Move("bed-1", new GridPoint(2, 3)).Paint("sofa-1", "blue"));

            var restored = Load(new RoomKeeper(path), SampleRoom.Layout, out var isUnreadable);

            Assert.That(isUnreadable, Is.False);
            Assert.That(restored.Get("bed-1").Position, Is.EqualTo(new GridPoint(2, 3)));
            Assert.That(restored.Get("sofa-1").Color.Id, Is.EqualTo("blue"));
            Assert.That(Directory.GetFiles(folder), Is.EqualTo(new[] { path }), "書きかけのファイルを残さない");
        }

        [TestCase(1, "charcoal")]
        [TestCase(2, "beige")]
        public void 選んだ雰囲気から始まり配置と選んだ色も残る(int index, string bedColor)
        {
            var keeper = new RoomKeeper(path);
            var style = SampleRoom.Styles[index];
            keeper.Keep(Load(keeper, SampleRoom.Layout, out _).Move("bed-1", new GridPoint(2, 3)).Paint("sofa-1", "blue").WithStyle(style));

            var restored = Load(new RoomKeeper(path), SampleRoom.Layout, out _);

            Assert.That(restored.Style, Is.SameAs(style));
            Assert.That(restored.Get("bed-1").Position, Is.EqualTo(new GridPoint(2, 3)));
            Assert.That(restored.Get("sofa-1").Color.Id, Is.EqualTo("blue"));
            Assert.That(restored.Get("bed-1").Color.Id, Is.EqualTo(bedColor));
        }

        [Test]
        public void 変わっていなければ書かない()
        {
            var keeper = new RoomKeeper(path);

            keeper.Keep(Load(keeper, SampleRoom.Layout, out _));

            Assert.That(File.Exists(path), Is.False);
        }

        [TestCase("")]
        [TestCase("{ 途中で切れた")]
        [TestCase("{ \"version\": 99 }")]
        public void 読めないファイルなら最初の配置から始まり次の変更で上書きする(string broken)
        {
            File.WriteAllText(path, broken);
            LogAssert.Expect(LogType.Warning, new Regex("読めませんでした"));
            var keeper = new RoomKeeper(path);
            var initial = SampleRoom.Layout;

            Assert.That(Load(keeper, initial, out var isUnreadable), Is.SameAs(initial));
            Assert.That(isUnreadable, Is.True);

            keeper.Keep(initial.Paint("sofa-1", "blue"));
            Assert.That(Load(new RoomKeeper(path), SampleRoom.Layout, out _).Get("sofa-1").Color.Id, Is.EqualTo("blue"));
        }

        [Test]
        public void 保存に続けて失敗しても知らせるのは一度でまた書けるようになれば保存する()
        {
            var keeper = new RoomKeeper(path);
            var failures = 0;
            keeper.Failed += () => failures++;
            var layout = Load(keeper, SampleRoom.Layout, out _);
            LogAssert.Expect(LogType.Warning, new Regex("保存できませんでした"));
            LogAssert.Expect(LogType.Warning, new Regex("保存できませんでした"));
            DeleteFolder();

            var blue = layout.Paint("sofa-1", "blue");
            keeper.Keep(blue);
            keeper.Keep(blue);
            keeper.Keep(layout.Paint("sofa-1", "sage"));
            Assert.That(failures, Is.EqualTo(1));

            Directory.CreateDirectory(folder);
            keeper.Keep(layout.Paint("sofa-1", "mustard"));
            Assert.That(Load(new RoomKeeper(path), SampleRoom.Layout, out _).Get("sofa-1").Color.Id, Is.EqualTo("mustard"));

            LogAssert.Expect(LogType.Warning, new Regex("保存できませんでした"));
            DeleteFolder();
            keeper.Keep(blue);
            Assert.That(failures, Is.EqualTo(2), "一度保存できたあとの失敗は、また知らせる");
        }

        [Test]
        public void 失敗した配置は変わるまで毎フレーム書き直さない()
        {
            var keeper = new RoomKeeper(path);
            var blue = Load(keeper, SampleRoom.Layout, out _).Paint("sofa-1", "blue");
            LogAssert.Expect(LogType.Warning, new Regex("保存できませんでした"));
            DeleteFolder();
            keeper.Keep(blue);

            Directory.CreateDirectory(folder);
            keeper.Keep(blue);

            Assert.That(File.Exists(path), Is.False);
        }

        [Test]
        public void 書いている途中で失敗しても前の保存が残る()
        {
            var keeper = new RoomKeeper(path);
            var layout = Load(keeper, SampleRoom.Layout, out _);
            keeper.Keep(layout.Paint("sofa-1", "blue"));
            LogAssert.Expect(LogType.Warning, new Regex("保存できませんでした"));
            Directory.CreateDirectory(path + ".new");

            keeper.Keep(layout.Paint("sofa-1", "sage"));

            Assert.That(Load(new RoomKeeper(path), SampleRoom.Layout, out _).Get("sofa-1").Color.Id, Is.EqualTo("blue"));
        }

        [Test]
        public void 書きかけのファイルが残っていても前の保存から始まり次も保存できる()
        {
            var keeper = new RoomKeeper(path);
            keeper.Keep(Load(keeper, SampleRoom.Layout, out _).Paint("sofa-1", "blue"));
            File.WriteAllText(path + ".new", "{ 途中で切れた");

            var reopened = new RoomKeeper(path);
            var layout = Load(reopened, SampleRoom.Layout, out _);
            Assert.That(layout.Get("sofa-1").Color.Id, Is.EqualTo("blue"));

            reopened.Keep(layout.Paint("sofa-1", "sage"));
            Assert.That(Load(new RoomKeeper(path), SampleRoom.Layout, out _).Get("sofa-1").Color.Id, Is.EqualTo("sage"));
        }

        private static RoomLayout Load(RoomKeeper keeper, RoomLayout initial, out bool isUnreadable)
        {
            return keeper.Load(initial, SampleRoom.Catalog, SampleRoom.Styles, out isUnreadable);
        }
    }
}
