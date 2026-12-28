using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    /// <summary>雰囲気の読み込みと切り替え、雰囲気の保存。</summary>
    public class RoomStyleTests
    {
        private static readonly FurnitureColor White = new FurnitureColor("white", "ホワイト", "#FFFFFF");
        private static readonly FurnitureColor Black = new FurnitureColor("black", "ブラック", "#000000");
        private static readonly FurnitureColor Red = new FurnitureColor("red", "レッド", "#FF0000");
        private static readonly Furniture Chair = new Furniture("chair", "いす", 2, 1, colors: new[] { White, Black, Red });
        private static readonly Furniture Plant = new Furniture("plant", "植物", 1, 1, limit: 2, colors: new[] { White, Black });
        private static readonly FurnitureCatalog Catalog = new FurnitureCatalog(new[] { Chair, Plant, Box });
        private static readonly RoomStyle Bright = Style("bright");
        private static readonly RoomStyle Calm = Style("calm", Chair, Plant);
        private static readonly RoomStyle[] Styles = { Bright, Calm };
        private static readonly RoomLayout Initial = Layout(Walled(6, 5), Place("chair-1", Chair, 1, 1), Place("box-1", Box, 5, 5)).WithStyle(Bright);

        private const string StyleJson = @"{ ""id"": ""calm"", ""name"": ""落ち着き"", ""theme"": { ""id"": ""rest"", ""name"": ""休む部屋"" },
  ""colors"": [{ ""furniture"": ""chair"", ""color"": ""black"" }, { ""furniture"": ""plant"", ""color"": ""black"" }] }";

        private static RoomStyle Style(string id, params Furniture[] blackFurniture)
        {
            return new RoomStyle(id, id, new Theme(id, id), blackFurniture.ToDictionary(item => item.Id, _ => Black));
        }

        private static RoomLayout Read(string json) => RoomSave.FromJson(json, Initial, Catalog, Styles);

        private static RoomLayout SaveAndRead(RoomLayout layout) => Read(RoomSave.ToJson(layout));

        private static string OldSave(string color)
        {
            return $"{{ \"version\": 1, \"room\": \"test\", \"placements\": [{{ \"id\": \"chair-1\", \"furniture\": \"chair\", \"x\": 2, \"y\": 3, \"rotation\": 90, \"color\": \"{color}\" }}] }}";
        }

        [Test]
        public void 雰囲気の名前とお題と家具の色を読める()
        {
            var style = RoomDataLoader.LoadStyle(StyleJson, Catalog);

            Assert.That(new[] { style.Id, style.Name, style.Theme.Id, style.Theme.Name }, Is.EqualTo(new[] { "calm", "落ち着き", "rest", "休む部屋" }));
            Assert.That(style.ColorOf(Chair), Is.SameAs(Black));
            Assert.That(style.ColorOf(Box), Is.Null);
        }

        [Test]
        public void 色を書いていない家具は先頭の色になる()
        {
            Assert.That(Bright.ColorOf(Chair), Is.SameAs(White));
        }

        [TestCase("\"name\": \"落ち着き\",", "", "name")]
        [TestCase("\"theme\": { \"id\": \"rest\", \"name\": \"休む部屋\" },", "", "theme")]
        [TestCase("\"name\": \"休む部屋\"", "\"nmae\": \"休む部屋\"", "nmae")]
        [TestCase("\"colors\"", "\"colours\"", "colours")]
        [TestCase("\"furniture\": \"chair\"", "\"furniture\": \"desk\"", "desk")]
        [TestCase("\"furniture\": \"plant\"", "\"furniture\": \"chair\"", "colors[1]")]
        [TestCase("{ \"furniture\": \"chair\", \"color\": \"black\" }", "{ \"furniture\": \"chair\", \"color\": \"gold\" }", "gold")]
        public void 雰囲気の書き間違いは場所が分かる(string oldText, string newText, string expected)
        {
            Assert.That(StyleJson, Does.Contain(oldText));

            var error = Assert.Throws<RoomDataException>(() => RoomDataLoader.LoadStyle(StyleJson.Replace(oldText, newText), Catalog));

            Assert.That(error.Message, Does.Contain(expected));
        }

        [Test]
        public void 雰囲気を変えても位置と向きは変わらず選んでいない色だけが変わる()
        {
            var before = AccessoryRules.Add(Initial.Move("chair-1", new GridPoint(3, 2)).Turn("chair-1", TurnDirection.Clockwise), Plant, new GridPoint(1, 4)).Layout
                .Paint("chair-1", "red");

            var after = before.WithStyle(Calm);

            Assert.That(after.Style, Is.SameAs(Calm));
            Assert.That(after.Placements.Select(item => (item.Id, item.Position, item.Rotation)),
                Is.EqualTo(before.Placements.Select(item => (item.Id, item.Position, item.Rotation))));
            Assert.That(after.Get("chair-1").Color, Is.SameAs(Red));
            Assert.That(after.Get("plant-1").Color, Is.SameAs(Black));
            Assert.That(before.Get("plant-1").Color, Is.SameAs(White));
        }

        [Test]
        public void 動かして回して足してしまっても雰囲気は残る()
        {
            var layout = Initial.WithStyle(Calm).Move("chair-1", new GridPoint(3, 3)).Turn("chair-1", TurnDirection.Clockwise);
            layout = AccessoryRules.Add(layout, Plant, new GridPoint(1, 4)).Layout;

            Assert.That(layout.Get("plant-1").Color, Is.SameAs(Black), "足した小物も雰囲気の色になる");
            Assert.That(AccessoryRules.PutAway(layout, "plant-1").Style, Is.SameAs(Calm));
            Assert.That(layout.Get("chair-1").IsPainted, Is.False);
        }

        [Test]
        public void 選んだ色は動かしても回しても選んだまま残る()
        {
            var layout = Initial.WithStyle(Calm).Paint("chair-1", "red");
            Assert.That(PlacementRules.TryTurnNearby(layout, "chair-1", TurnDirection.Clockwise, out var turnedNearby), Is.True);

            foreach (var changed in new[] { layout.Move("chair-1", new GridPoint(3, 3)), layout.Turn("chair-1", TurnDirection.Clockwise), turnedNearby })
            {
                Assert.That(changed.Get("chair-1").Color, Is.SameAs(Red));
                Assert.That(changed.Get("chair-1").IsPainted, Is.True);
            }
        }

        [Test]
        public void 行って戻ると元の色に戻る()
        {
            Assert.That(Initial.WithStyle(Calm).WithStyle(Bright).Get("chair-1").Color, Is.SameAs(White));
        }

        [Test]
        public void 雰囲気の最初の色と同じ色を選んでも選んだ色として残る()
        {
            var restored = SaveAndRead(Initial.Paint("chair-1", "white"));

            Assert.That(restored.Get("chair-1").IsPainted, Is.True);
            Assert.That(restored.WithStyle(Calm).Get("chair-1").Color, Is.SameAs(White));
        }

        [Test]
        public void 雰囲気と色を選んでいないことが保存して戻る()
        {
            var restored = SaveAndRead(Initial.WithStyle(Calm));

            Assert.That(restored.Style, Is.SameAs(Calm));
            Assert.That(restored.Get("chair-1").Color, Is.SameAs(Black));
            Assert.That(restored.WithStyle(Bright).Get("chair-1").Color, Is.SameAs(White));
        }

        [Test]
        public void 部屋の外から戻した家具も色を選んだかを引き継ぐ()
        {
            var outside = Initial.WithStyle(Calm).Move("chair-1", new GridPoint(50, 50));

            var unpainted = SaveAndRead(outside).Get("chair-1");
            var painted = SaveAndRead(outside.Paint("chair-1", "red")).Get("chair-1");

            Assert.That(new[] { unpainted.Position, painted.Position }, Is.All.EqualTo(new GridPoint(1, 1)));
            Assert.That((unpainted.IsPainted, unpainted.Color), Is.EqualTo((false, Black)));
            Assert.That((painted.IsPainted, painted.Color), Is.EqualTo((true, Red)));
        }

        [Test]
        public void 雰囲気を選べる前の保存データは最初の雰囲気で読める()
        {
            var restored = Read(OldSave("red"));

            Assert.That(restored.Style, Is.SameAs(Bright));
            Assert.That(restored.Get("chair-1").Position, Is.EqualTo(new GridPoint(2, 3)));
            Assert.That(restored.Get("chair-1").Rotation, Is.EqualTo(Rotation.Deg90));
            Assert.That(restored.WithStyle(Calm).Get("chair-1").Color, Is.SameAs(Red), "選んだ色は残る");
        }

        [Test]
        public void 前の保存データで最初の色のままの家具は選んでいないとみなす()
        {
            Assert.That(Read(OldSave("white")).WithStyle(Calm).Get("chair-1").Color, Is.SameAs(Black));
        }

        [Test]
        public void 知らない雰囲気の保存データは最初の雰囲気で読み配置と色は残す()
        {
            var restored = Read(OldSave("white").Replace("\"room\"", "\"style\": \"future\", \"room\""));

            Assert.That(restored.Style, Is.SameAs(Bright));
            Assert.That(restored.Get("chair-1").Position, Is.EqualTo(new GridPoint(2, 3)));
            Assert.That(restored.Get("chair-1").IsPainted, Is.True);
        }

        [Test]
        public void 雰囲気が文字でない保存データは断る()
        {
            Assert.Throws<RoomDataException>(() => Read(OldSave("white").Replace("\"room\"", "\"style\": 3, \"room\"")));
        }
    }
}
