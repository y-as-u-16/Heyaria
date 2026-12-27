using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    /// <summary>家具の色の読み込みと色替え。</summary>
    public class FurnitureColorTests
    {
        private const string CatalogJson = @"{
  ""colors"": [
    { ""id"": ""beige"", ""name"": ""ベージュ"", ""hex"": ""#D8CDBC"" },
    { ""id"": ""sage"", ""name"": ""セージ"", ""hex"": ""#9fa892"" }
  ],
  ""furniture"": [
    { ""id"": ""sofa"", ""name"": ""ソファ"", ""width"": 3, ""depth"": 1, ""colors"": [""sage"", ""beige""] },
    { ""id"": ""rug"", ""name"": ""ラグ"", ""width"": 3, ""depth"": 2, ""flat"": true, ""limit"": 3 },
    { ""id"": ""washer"", ""name"": ""洗濯機"", ""width"": 2, ""depth"": 2 }
  ]
}";

        [Test]
        public void 家具ごとの色を書いた順に読める()
        {
            var sofa = Load("sofa");

            Assert.That(sofa.Colors.Select(color => color.Id), Is.EqualTo(new[] { "sage", "beige" }));
            Assert.That(sofa.Colors[1].Name, Is.EqualTo("ベージュ"));
            Assert.That(new[] { sofa.Colors[0].Red, sofa.Colors[0].Green, sofa.Colors[0].Blue }, Is.EqualTo(new[] { 0x9F, 0xA8, 0x92 }));
        }

        [Test]
        public void 色と上限は省ける()
        {
            Assert.That(Load("washer").Colors, Is.Empty);
            Assert.That(Load("washer").IsAccessory, Is.False);
            Assert.That(Load("rug").IsAccessory, Is.True);
            Assert.That(Load("rug").Limit, Is.EqualTo(3));
        }

        [TestCase("\"#D8CDBC\"", "\"D8CDBC\"", "colors[0].hex")]
        [TestCase("\"#D8CDBC\"", "\"#D8CDB\"", "colors[0].hex")]
        [TestCase("\"#D8CDBC\"", "\"#D8CDBC0\"", "colors[0].hex")]
        [TestCase("\"#D8CDBC\"", "\"#D8CDBG\"", "colors[0].hex")]
        [TestCase("\"#D8CDBC\"", "\"#D8CDBC\\n\"", "colors[0].hex")]
        [TestCase("\"#D8CDBC\"", "123", "colors[0].hex")]
        [TestCase("\"id\": \"sage\"", "\"id\": \"beige\"", "colors[1].id")]
        [TestCase("\"name\": \"セージ\"", "\"label\": \"セージ\"", "label")]
        [TestCase("[\"sage\", \"beige\"]", "[\"sage\", \"navy\"]", "navy")]
        [TestCase("[\"sage\", \"beige\"]", "[\"sage\", \"sage\"]", "sage")]
        [TestCase("[\"sage\", \"beige\"]", "\"sage\"", "furniture[0].colors")]
        [TestCase("\"limit\": 3", "\"limit\": 0", "furniture[1].limit")]
        [TestCase("\"limit\": 3", "\"limit\": -1", "furniture[1].limit")]
        [TestCase("\"limit\": 3", "\"limit\": 100", "furniture[1].limit")]
        [TestCase("\"limit\": 3", "\"limit\": \"3\"", "furniture[1].limit")]
        public void 色と上限の書き間違いは場所が分かる(string oldText, string newText, string expected)
        {
            Assert.That(CatalogJson, Does.Contain(oldText));

            var error = Assert.Throws<RoomDataException>(() => RoomDataLoader.LoadCatalog(CatalogJson.Replace(oldText, newText)));

            Assert.That(error.Message, Does.Contain(expected));
        }

        [Test]
        public void 置いた家具は先頭の色で始まる()
        {
            Assert.That(Place("a", Load("sofa"), 1, 1).Color.Id, Is.EqualTo("sage"));
            Assert.That(Place("a", Load("washer"), 1, 1).Color, Is.Null);
        }

        [Test]
        public void 色を変えても元の配置とほかの家具は変わらない()
        {
            var sofa = Load("sofa");
            var before = Layout(Walled(8, 8), Place("a", sofa, 1, 1), Place("b", sofa, 1, 3));

            var after = before.Paint("a", "beige");

            Assert.That(after.Get("a").Color.Id, Is.EqualTo("beige"));
            Assert.That(after.Get("b").Color.Id, Is.EqualTo("sage"));
            Assert.That(before.Get("a").Color.Id, Is.EqualTo("sage"));
        }

        [Test]
        public void 動かしても回しても色は残る()
        {
            var layout = Layout(Walled(8, 8), Place("a", Load("sofa"), 3, 3)).Paint("a", "beige");

            Assert.That(layout.Move("a", new GridPoint(2, 2)).Get("a").Color.Id, Is.EqualTo("beige"));
            Assert.That(layout.Turn("a", TurnDirection.Clockwise).Get("a").Color.Id, Is.EqualTo("beige"));
            Assert.That(PlacementRules.TryTurnNearby(layout, "a", TurnDirection.Clockwise, out var turned), Is.True);
            Assert.That(turned.Get("a").Color.Id, Is.EqualTo("beige"));
        }

        [Test]
        public void その家具に無い色や置いていない家具はエラーになる()
        {
            var layout = Layout(Walled(8, 8), Place("a", Load("sofa"), 1, 1), Place("b", Load("washer"), 1, 4));

            Assert.That(() => layout.Paint("a", "navy"), Throws.ArgumentException.With.Message.Contains("navy"));
            Assert.That(() => layout.Paint("b", "sage"), Throws.ArgumentException);
            Assert.That(() => layout.Paint("x", "sage"), Throws.ArgumentException);
        }

        private static Furniture Load(string id)
        {
            Assert.That(RoomDataLoader.LoadCatalog(CatalogJson).TryGet(id, out var furniture), Is.True);
            return furniture;
        }
    }
}
