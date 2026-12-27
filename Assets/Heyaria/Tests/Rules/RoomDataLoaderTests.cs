using System;
using System.Linq;
using NUnit.Framework;

namespace Heyaria.Rules.Tests
{
    public class RoomDataLoaderTests
    {
        private const string CatalogJson = @"{
  ""furniture"": [
    { ""id"": ""sofa"", ""name"": ""ソファ"", ""width"": 3, ""depth"": 1 },
    { ""id"": ""rug"", ""name"": ""ラグ"", ""width"": 3, ""depth"": 2, ""flat"": true, ""walkable"": true },
    { ""id"": ""cushion"", ""name"": ""クッション"", ""width"": 1, ""depth"": 1, ""walkable"": true },
    { ""id"": ""fridge"", ""name"": ""冷蔵庫"", ""width"": 2, ""depth"": 2, ""tall"": true }
  ]
}";

        private const string RoomJson = @"{
  ""id"": ""room"",
  ""name"": ""部屋"",
  ""passageWidth"": 1,
  ""map"": [""######"", ""#....#"", ""#.bb.#"", ""#....#"", ""######""],
  ""entrance"": { ""x"": 1, ""y"": 1 },
  ""goals"": [{ ""id"": ""window"", ""name"": ""窓"", ""cells"": [{ ""x"": 4, ""y"": 3 }] }],
  ""placements"": [{ ""id"": ""sofa-1"", ""furniture"": ""sofa"", ""x"": 1, ""y"": 3, ""rotation"": 90 }]
}";

        private static RoomLayout LoadRoom(string json)
        {
            return RoomDataLoader.LoadRoom(json, RoomDataLoader.LoadCatalog(CatalogJson));
        }

        private static string Replace(string json, string oldText, string newText)
        {
            Assert.That(json, Does.Contain(oldText), "置き換える文字列が元の JSON に無い");
            return json.Replace(oldText, newText);
        }

        private static void AssertCatalogError(string json, params string[] expected)
        {
            AssertMessage(Assert.Throws<RoomDataException>(() => RoomDataLoader.LoadCatalog(json)), expected);
        }

        private static void AssertRoomError(string json, params string[] expected)
        {
            AssertMessage(Assert.Throws<RoomDataException>(() => LoadRoom(json)), expected);
        }

        private static void AssertMessage(Exception error, string[] expected)
        {
            foreach (var part in expected) Assert.That(error.Message, Does.Contain(part));
        }

        [Test]
        public void お題を読める()
        {
            var theme = RoomDataLoader.LoadTheme("{ \"id\": \"nordic\", \"name\": \"北欧風\" }");

            Assert.That(theme.Id, Is.EqualTo("nordic"));
            Assert.That(theme.Name, Is.EqualTo("北欧風"));
        }

        [TestCase("{ \"id\": \"nordic\" }", "name")]
        [TestCase("{ \"id\": \"nordic\", \"name\": \"北欧風\", \"nmae\": \"\" }", "nmae")]
        public void お題の書き間違いは場所が分かるエラーにする(string json, string expected)
        {
            AssertMessage(Assert.Throws<RoomDataException>(() => RoomDataLoader.LoadTheme(json)), new[] { expected });
        }

        [Test]
        public void 家具の一覧を読める()
        {
            var catalog = RoomDataLoader.LoadCatalog(CatalogJson);

            Assert.That(catalog.Furniture.Select(f => f.Id), Is.EqualTo(new[] { "sofa", "rug", "cushion", "fridge" }));
            Assert.That(catalog.TryGet("rug", out var rug), Is.True);
            Assert.That(rug.Name, Is.EqualTo("ラグ"));
            Assert.That(rug.Width, Is.EqualTo(3));
            Assert.That(rug.Depth, Is.EqualTo(2));
            Assert.That(rug.IsFlat, Is.True);
            Assert.That(rug.IsWalkable, Is.True);
            Assert.That(rug.IsTall, Is.False);
            Assert.That(catalog.TryGet("cushion", out var cushion), Is.True);
            Assert.That(cushion.IsWalkable, Is.True);
            Assert.That(cushion.IsFlat, Is.False);
            Assert.That(catalog.TryGet("fridge", out var fridge) && fridge.IsTall, Is.True);
        }

        [Test]
        public void 部屋と最初の配置を読める()
        {
            var layout = LoadRoom(RoomJson);

            Assert.That(layout.Room.Id, Is.EqualTo("room"));
            Assert.That(layout.Room.Name, Is.EqualTo("部屋"));
            Assert.That(layout.Room.PassageWidth, Is.EqualTo(1));
            Assert.That(layout.Room.Entrance, Is.EqualTo(new GridPoint(1, 1)));
            Assert.That(layout.Room.Map.Width, Is.EqualTo(6));
            Assert.That(layout.Room.Map.Depth, Is.EqualTo(5));
            Assert.That(layout.Room.Map.KindAt(new GridPoint(2, 2)), Is.EqualTo(CellKind.Beam));
            Assert.That(layout.Room.Goals.Single().Name, Is.EqualTo("窓"));
            Assert.That(layout.Room.Goals.Single().Cells, Is.EqualTo(new[] { new GridPoint(4, 3) }));
            var sofa = layout.Get("sofa-1");
            Assert.That(sofa.Furniture.Id, Is.EqualTo("sofa"));
            Assert.That(sofa.Rotation, Is.EqualTo(Rotation.Deg90));
            Assert.That(sofa.Footprint, Is.EqualTo(new CellRect(new GridPoint(1, 3), 1, 3)));
        }

        [Test]
        public void 重なった配置も読めて判定で分かる()
        {
            Assert.That(PlacementRules.InspectAll(LoadRoom(RoomJson)).CanPlace, Is.False);
        }

        [Test]
        public void 家具を置いていない部屋も読める()
        {
            var placements = RoomJson.Substring(RoomJson.IndexOf("  \"placements\"", StringComparison.Ordinal));

            Assert.That(LoadRoom(Replace(RoomJson, placements, "  \"placements\": [] }")).Placements, Is.Empty);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("{")]
        [TestCase("{ \"furniture\": [ }")]
        [TestCase("{ \"furniture\": [] } }")]
        [TestCase("{ \"furniture\": [] } { }")]
        [TestCase("{ \"furniture\": [], \"furniture\": [] }")]
        [TestCase("furniture")]
        public void 壊れたJSONは読めないと分かる(string json)
        {
            AssertCatalogError(json, "JSON を読めません");
        }

        [Test]
        public void 深すぎる入れ子でも落ちずにエラーになる()
        {
            AssertCatalogError(new string('[', 100000), "JSON を読めません");
        }

        [Test]
        public void 壊れたJSONの元の例外を残す()
        {
            Assert.That(() => RoomDataLoader.LoadCatalog("{"), Throws.TypeOf<RoomDataException>().With.InnerException.Not.Null);
        }

        [Test]
        public void nullを渡すと引数のエラーになる()
        {
            Assert.That(() => RoomDataLoader.LoadCatalog(null), Throws.ArgumentNullException);
            Assert.That(() => RoomDataLoader.LoadRoom(null, RoomDataLoader.LoadCatalog(CatalogJson)), Throws.ArgumentNullException);
            Assert.That(() => RoomDataLoader.LoadRoom(RoomJson, null), Throws.ArgumentNullException);
        }

        [TestCase("[]", "オブジェクト")]
        [TestCase("null", "オブジェクト")]
        [TestCase("{}", "furniture", "ありません")]
        [TestCase("{ \"furniture\": {} }", "furniture", "配列")]
        [TestCase("{ \"furniture\": [1] }", "furniture[0]", "オブジェクト")]
        [TestCase("{ \"furniture\": [,] }", "furniture[0]", "オブジェクト")]
        public void JSONの形が違うと場所と理由が分かる(string json, params string[] expected)
        {
            AssertCatalogError(json, expected);
        }

        [TestCase("\"width\": 3, \"depth\": 1", "\"depth\": 1", "furniture[0].width", "ありません")]
        [TestCase("\"depth\": 1", "\"depth\": -1", "furniture[0]", "depth", "-1")]
        [TestCase("\"depth\": 1", "\"depth\": 0", "furniture[0]", "depth", "0")]
        [TestCase("\"depth\": 1", "\"depth\": 101", "furniture[0]", "depth", "100")]
        [TestCase("\"depth\": 1", "\"depth\": 1.5", "furniture[0].depth", "整数")]
        [TestCase("\"depth\": 1", "\"depth\": \"1\"", "furniture[0].depth", "整数")]
        [TestCase("\"depth\": 1", "\"depth\": null", "furniture[0].depth", "整数")]
        [TestCase("\"depth\": 1", "\"depth\": -3000000000", "furniture[0].depth", "整数")]
        [TestCase("\"depth\": 1", "\"depth\": 3000000000", "furniture[0].depth", "整数")]
        [TestCase("\"depth\": 1", "\"depth\": 99999999999999999999999", "furniture[0].depth", "整数")]
        [TestCase("\"id\": \"rug\"", "\"id\": \"sofa\"", "sofa", "重複")]
        [TestCase("\"id\": \"rug\"", "\"id\": \" \"", "furniture[1].id", "空")]
        [TestCase("\"id\": \"rug\"", "\"id\": 5", "furniture[1].id", "文字列")]
        [TestCase("\"flat\": true", "\"flat\": \"true\"", "furniture[1].flat", "true か false")]
        [TestCase("\"flat\": true", "\"flatt\": true", "furniture[1]", "flatt", "知らない項目")]
        public void 家具のおかしな値は場所と理由が分かる(string oldText, string newText, params string[] expected)
        {
            AssertCatalogError(Replace(CatalogJson, oldText, newText), expected);
        }

        [TestCase("\"furniture\": \"sofa\"", "\"furniture\": \"piano\"", "placements[0].furniture", "piano", "知らない家具 ID")]
        [TestCase("\"rotation\": 90", "\"rotation\": 45", "placements[0].rotation", "45", "270")]
        [TestCase("\"rotation\": 90", "\"rotation\": 360", "placements[0].rotation", "360")]
        [TestCase(", \"rotation\": 90", "", "placements[0].rotation", "ありません")]
        [TestCase("\"passageWidth\": 1", "\"passageWidth\": 0", "passageWidth", "1 以上")]
        [TestCase("\"passageWidth\": 1", "\"passageWidth\": 4", "entrance（", "広さがありません")]
        [TestCase("\"passageWidth\": 1", "\"passageWidth\": 6", "passageWidth", "5 以下")]
        [TestCase("\"passageWidth\": 1", "\"passageWidth\": 2147483647", "passageWidth", "5 以下")]
        [TestCase("\"#.bb.#\"", "\"#.bb#\"", "map", "2", "長さ")]
        [TestCase("\"#.bb.#\"", "\"#.x..#\"", "map", "x", "知らない文字")]
        [TestCase("\"#.bb.#\"", "5", "map[2]", "文字列")]
        [TestCase("\"entrance\": { \"x\": 1", "\"entrance\": { \"x\": 0", "入口", "(0, 1)")]
        [TestCase("\"entrance\": { \"x\": 1", "\"entrance\": { \"x\": -9", "入口", "(-9, 1)")]
        [TestCase("\"entrance\": { \"x\": 1, \"y\": 1 }", "\"entrance\": 1", "entrance", "オブジェクト")]
        [TestCase("{ \"x\": 4, \"y\": 3 }", "{ \"x\": 5, \"y\": 3 }", "window", "(5, 3)")]
        [TestCase("{ \"x\": 4, \"y\": 3 }", "", "window", "cells")]
        [TestCase("\"#.bb.#\"", "\"######\"", "window", "行けません")]
        public void 部屋のおかしな値は場所と理由が分かる(string oldText, string newText, params string[] expected)
        {
            AssertRoomError(Replace(RoomJson, oldText, newText), expected);
        }

        [TestCase("[]")]
        [TestCase("[\"\"]")]
        public void 空の間取りはエラーになる(string map)
        {
            const string original = @"[""######"", ""#....#"", ""#.bb.#"", ""#....#"", ""######""]";

            AssertRoomError(Replace(RoomJson, original, map), "map", "空");
        }

        [Test]
        public void 行き先が1つも無い部屋はエラーになる()
        {
            const string goal = @"{ ""id"": ""window"", ""name"": ""窓"", ""cells"": [{ ""x"": 4, ""y"": 3 }] }";

            AssertRoomError(Replace(RoomJson, goal, ""), "goals", "1 つ以上");
        }

        [Test]
        public void 重複した行き先と配置のIDはエラーになる()
        {
            const string goal = @"{ ""id"": ""window"", ""name"": ""窓"", ""cells"": [{ ""x"": 4, ""y"": 3 }] }";
            const string placement = @"{ ""id"": ""sofa-1"", ""furniture"": ""sofa"", ""x"": 1, ""y"": 3, ""rotation"": 90 }";

            AssertRoomError(Replace(RoomJson, goal, goal + "," + goal), "goals[1].id（", "window", "重複");
            AssertRoomError(Replace(RoomJson, placement, placement + "," + placement), "placements[1].id（", "sofa-1", "重複");
        }

        [TestCase("\"passageWidth\": 1", "\"passageWidth\": 0", "passageWidth（4 行目）")]
        [TestCase("{ \"x\": 1, \"y\": 1 }", "{ \"x\": 0, \"y\": 1 }", "entrance（6 行目）")]
        [TestCase("{ \"x\": 4, \"y\": 3 }", "{ \"x\": 4, \"y\": 3 }, { \"x\": 5, \"y\": 3 }", "goals[0].cells[1]（7 行目）")]
        [TestCase("\"cells\": [{ \"x\": 4, \"y\": 3 }]", "\"cells\": []", "goals[0].cells（7 行目）")]
        [TestCase("\"#.bb.#\"", "\"#.bb#\"", "map[2]（5 行目）")]
        [TestCase("\"#.bb.#\"", "\"#.xb.#\"", "map[2]（5 行目）")]
        [TestCase("\"cells\": [{ \"x\": 4, \"y\": 3 }] }", "\"cells\": [{ \"x\": 4, \"y\": 3 }] }, { \"id\": \"b\", \"name\": \"b\", \"cells\": [{ \"x\": 0, \"y\": 0 }] }", "goals[1].cells[0]（7 行目）")]
        [TestCase("\"id\": \"room\"", "\"id\": \"room\", \"size\": 1", "size（2 行目）: 知らない項目")]
        [TestCase("\"id\": \"window\"", "\"id\": \"window\", \"size\": 1", "goals[0].size（7 行目）: 知らない項目")]
        [TestCase("{ \"x\": 1, \"y\": 1 }", "{ \"x\": 1, \"y\": 1, \"z\": 1 }", "entrance.z（6 行目）: 知らない項目")]
        [TestCase("\"y\": 3, \"rotation\"", "\"rot\": 3, \"rotation\"", "placements[0].rot（8 行目）")]
        public void 部屋のエラーは書いた場所を指す(string oldText, string newText, string expected)
        {
            AssertRoomError(Replace(RoomJson, oldText, newText), expected);
        }

        [TestCase("\"furniture\": [", "\"version\": 1, \"furniture\": [", "version（2 行目）: 知らない項目")]
        [TestCase("\"width\": 3, \"depth\": 2", "\"width\": 101, \"depth\": 2", "furniture[1].width（4 行目）")]
        [TestCase("\"depth\": 2, \"flat\"", "\"depth\": 0, \"flat\"", "furniture[1].depth（4 行目）")]
        [TestCase("\"id\": \"rug\"", "\"id\": \"sofa\"", "furniture[1].id（4 行目）")]
        public void 家具のエラーは書いた場所を指す(string oldText, string newText, string expected)
        {
            AssertCatalogError(Replace(CatalogJson, oldText, newText), expected);
        }

        [TestCase("010")]
        [TestCase("-010")]
        [TestCase("0x10")]
        public void 別の数に読み替えられる書き方はエラーになる(string number)
        {
            AssertRoomError(Replace(RoomJson, "\"x\": 1, \"y\": 3", "\"x\": " + number + ", \"y\": 3"), number, "10 進数", "8 行目");
        }

        [Test]
        public void 文字列の中の0から始まる数字は読める()
        {
            var catalog = RoomDataLoader.LoadCatalog(Replace(CatalogJson, "\"name\": \"ソファ\"", "\"name\": \"\\\"型番 007 0x1F\""));

            Assert.That(catalog.Furniture[0].Name, Is.EqualTo("\"型番 007 0x1F"));
        }

        [TestCase(100, true)]
        [TestCase(101, false)]
        public void 間取りと家具は一辺100マスまで(int size, bool expected)
        {
            var maxSizeCreations = new TestDelegate[]
            {
                () => new RoomMap(new[] { new string('.', size) }),
                () => new RoomMap(Enumerable.Repeat(".", size).ToArray()),
                () => new Furniture("a", "a", size, 1),
                () => new Furniture("a", "a", 1, size),
            };

            foreach (var create in maxSizeCreations)
            {
                if (expected) Assert.That(create, Throws.Nothing);
                else Assert.That(create, Throws.TypeOf<RoomDataException>().With.Message.Contains("100"));
            }
        }

        [TestCase("// 010\n")]
        [TestCase("// 0x10\r\n")]
        [TestCase("/* 010 */")]
        public void コメントの中の0から始まる数字は読み飛ばす(string comment)
        {
            Assert.That(RoomDataLoader.LoadCatalog(comment + CatalogJson).Furniture.Count, Is.EqualTo(4));
        }

        [TestCase("\"", "\\\"", "\\")]
        [TestCase("'", "\\'", "\\")]
        [TestCase("/*", "/* ", "")]
        public void 閉じていない文字列やコメントが長くてもすぐエラーになる(string opening, string repeated, string ending)
        {
            var json = "{ " + opening + string.Concat(Enumerable.Repeat(repeated, 40000)) + ending;
            var watch = System.Diagnostics.Stopwatch.StartNew();

            AssertCatalogError(json, "JSON を読めません");

            Assert.That(watch.Elapsed.TotalSeconds, Is.LessThan(2));
        }

        [Test]
        public void IDは大文字と小文字を区別する()
        {
            AssertRoomError(Replace(RoomJson, "\"furniture\": \"sofa\"", "\"furniture\": \"Sofa\""), "知らない家具 ID");
        }

        [Test]
        public void 日付のような名前も文字のまま読める()
        {
            var catalog = RoomDataLoader.LoadCatalog(Replace(CatalogJson, "\"name\": \"ソファ\"", "\"name\": \"2026-12-27T00:00:00Z\""));

            Assert.That(catalog.Furniture[0].Name, Is.EqualTo("2026-12-27T00:00:00Z"));
        }
    }
}
