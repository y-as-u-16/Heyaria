using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    public class RoomSaveTests
    {
        private static readonly FurnitureColor White = new FurnitureColor("white", "ホワイト", "#FFFFFF");
        private static readonly FurnitureColor Black = new FurnitureColor("black", "ブラック", "#000000");
        private static readonly Furniture Chair = new Furniture("chair", "いす", 2, 1, colors: new[] { White, Black });
        private static readonly Furniture Plant = new Furniture("plant", "植物", 1, 1, limit: 2, colors: new[] { White, Black });
        private static readonly Furniture Lamp = new Furniture("lamp", "ランプ", 1, 1, limit: 2);
        private static readonly FurnitureCatalog Catalog = new FurnitureCatalog(new[] { Chair, Plant, Lamp, Box });
        private static readonly Room SmallRoom = Walled(6, 5);
        private static readonly RoomLayout Initial = Layout(SmallRoom, Place("chair-1", Chair, 1, 1), Place("box-1", Box, 5, 5));

        private static RoomLayout Read(string json) => RoomSave.FromJson(json, Initial, Catalog, new RoomStyle[0]);

        private static string Json(params string[] placements)
        {
            return $"{{ \"version\": 1, \"room\": \"test\", \"placements\": [{string.Join(", ", placements)}] }}";
        }

        private static string Item(string id, string furniture, int x, int y, int rotation = 0, string color = null)
        {
            var colorPart = color == null ? "" : $", \"color\": \"{color}\"";
            return $"{{ \"id\": \"{id}\", \"furniture\": \"{furniture}\", \"x\": {x}, \"y\": {y}, \"rotation\": {rotation}{colorPart} }}";
        }

        private static string[] Describe(RoomLayout layout)
        {
            return layout.Placements.Select(item => $"{item.Id} {item.Furniture.Id} {item.Position} {(int)item.Rotation} {item.Color?.Id}").ToArray();
        }

        [Test]
        public void 書いて読むと位置と向きと色と小物が元に戻る()
        {
            var decorated = AccessoryRules.Add(Initial.Move("chair-1", new GridPoint(3, 2)).Turn("chair-1", TurnDirection.Clockwise).Paint("chair-1", "black"),
                Plant, new GridPoint(4, 4)).Layout;
            decorated = decorated.Paint("plant-1", "black");

            var restored = Read(RoomSave.ToJson(decorated));

            Assert.That(Describe(restored), Is.EqualTo(Describe(decorated)));
            Assert.That(restored.Room, Is.SameAs(Initial.Room));
        }

        [Test]
        public void 種類の違う小物を交互に置いた順番も元に戻る()
        {
            var restored = Read(Json(Item("plant-1", "plant", 1, 3), Item("lamp-1", "lamp", 2, 3), Item("plant-2", "plant", 3, 3)));

            Assert.That(restored.Placements.Skip(2).Select(item => item.Id), Is.EqualTo(new[] { "plant-1", "lamp-1", "plant-2" }));
        }

        [TestCase(0, 0)]
        [TestCase(6, 6)]
        public void 間取りの端ぎりぎりに置いてもそのまま戻る(int x, int y)
        {
            var restored = Read(Json(Item("chair-1", "chair", x, y), Item("plant-1", "plant", x, y)));

            Assert.That(restored.Get("chair-1").Position, Is.EqualTo(new GridPoint(x, y)));
            Assert.That(restored.Get("plant-1").Position, Is.EqualTo(new GridPoint(x, y)));
        }

        [Test]
        public void IDが同じでも別の家具になっていたら最初の状態にする()
        {
            Assert.That(Describe(Read(Json(Item("chair-1", "box", 2, 3)))), Is.EqualTo(Describe(Initial)));
        }

        [Test]
        public void はみ出した小物は上限の数に入れない()
        {
            var restored = Read(Json(Item("plant-1", "plant", -1, 3), Item("plant-2", "plant", 2, 3), Item("plant-3", "plant", 3, 3)));

            Assert.That(restored.Placements.Skip(2).Select(item => item.Id), Is.EqualTo(new[] { "plant-2", "plant-3" }));
        }

        [Test]
        public void 重なった置き方もそのまま戻る()
        {
            var overlapping = Initial.Move("box-1", new GridPoint(1, 1));

            Assert.That(Describe(Read(RoomSave.ToJson(overlapping))), Is.EqualTo(Describe(overlapping)));
        }

        [Test]
        public void 保存するデータに版の番号が入る()
        {
            Assert.That(RoomSave.ToJson(Initial).Replace(" ", ""), Does.Contain("\"version\":1"));
        }

        [TestCase("")]
        [TestCase("{ 途中で切れた")]
        [TestCase("[]")]
        [TestCase("{}")]
        [TestCase("{ \"version\": 1, \"room\": \"test\" }")]
        [TestCase("{ \"version\": 1, \"room\": \"test\", \"placements\": {} }")]
        [TestCase("{ \"version\": 1, \"room\": \"test\", \"placements\": [1] }")]
        [TestCase("{ \"version\": \"1\", \"room\": \"test\", \"placements\": [] }")]
        [TestCase("{ \"version\": 1, \"room\": \"test\", \"placements\": [{ \"id\": \"a\", \"furniture\": \"box\", \"x\": 1, \"y\": 1, \"rotation\": 0, \"color\": 3 }] }")]
        [TestCase("{ \"version\": 0, \"room\": \"test\", \"placements\": [] }")]
        [TestCase("{ \"version\": 2, \"room\": \"test\", \"placements\": [] }")]
        [TestCase("{ \"version\": 1, \"room\": \"other\", \"placements\": [] }")]
        public void 壊れているか版や部屋が違うデータは断る(string json)
        {
            Assert.Throws<RoomDataException>(() => Read(json));
        }

        [Test]
        public void おかしな向きや重複したIDは断る()
        {
            Assert.Throws<RoomDataException>(() => Read(Json(Item("chair-1", "chair", 1, 1, 45))));
            Assert.Throws<RoomDataException>(() => Read(Json(Item("plant-1", "plant", 1, 3), Item("plant-1", "plant", 2, 3))));
            Assert.Throws<RoomDataException>(() => Read(Json(Item("chair-1", "plant", 2, 3))));
        }

        [Test]
        public void 一覧から消えた家具だけを飛ばして残りは戻す()
        {
            var restored = Read(Json(Item("old-1", "old", 1, 1), Item("chair-1", "chair", 2, 3), Item("plant-1", "plant", 4, 4)));

            Assert.That(Describe(restored), Is.EqualTo(new[] { "chair-1 chair (2, 3) 0 white", "box-1 box (5, 5) 0 ", "plant-1 plant (4, 4) 0 white" }));
        }

        [Test]
        public void 部屋に無い家具は小物でなければ飛ばす()
        {
            Assert.That(Describe(Read(Json(Item("chair-9", "chair", 2, 3)))), Is.EqualTo(Describe(Initial)));
        }

        [Test]
        public void 選べなくなった色は最初の色にする()
        {
            var restored = Read(Json(Item("chair-1", "chair", 2, 3, 0, "gold"), Item("box-1", "box", 4, 4, 0, "gold"), Item("plant-1", "plant", 1, 3)));

            Assert.That(Describe(restored), Is.EqualTo(new[] { "chair-1 chair (2, 3) 0 white", "box-1 box (4, 4) 0 ", "plant-1 plant (1, 3) 0 white" }));
        }

        [TestCase(-1, 1)]
        [TestCase(1, -1)]
        [TestCase(8, 1)]
        [TestCase(1, 7)]
        [TestCase(int.MaxValue, 1)]
        [TestCase(1, int.MinValue)]
        public void 間取りからはみ出す家具は最初の場所に戻し小物は飛ばす(int x, int y)
        {
            var restored = Read(Json(Item("chair-1", "chair", x, y, 90, "black"), Item("plant-1", "plant", x, y)));

            Assert.That(Describe(restored), Is.EqualTo(new[] { "chair-1 chair (1, 1) 0 black", "box-1 box (5, 5) 0 " }), "選んだ色は残す");
        }

        [TestCase(6, 0, 6)]
        [TestCase(7, 0, 1)]
        [TestCase(7, 90, 7)]
        public void 端に収まるかは回したあとの大きさで決める(int x, int rotation, int expectedX)
        {
            Assert.That(Read(Json(Item("chair-1", "chair", x, 1, rotation))).Get("chair-1").Position.X, Is.EqualTo(expectedX));
        }

        [Test]
        public void 上限を超えた小物は先に置いたものだけ戻す()
        {
            var restored = Read(Json(Item("plant-1", "plant", 1, 3), Item("plant-2", "plant", 2, 3), Item("plant-3", "plant", 3, 3)));

            Assert.That(restored.Placements.Where(item => item.Furniture == Plant).Select(item => item.Id), Is.EqualTo(new[] { "plant-1", "plant-2" }));
        }

        [Test]
        public void 最初からある小物をしまったらしまったまま戻る()
        {
            var initial = Layout(SmallRoom, Place("plant-1", Plant, 1, 1));

            var restored = RoomSave.FromJson(RoomSave.ToJson(AccessoryRules.PutAway(initial, "plant-1")), initial, Catalog, new RoomStyle[0]);

            Assert.That(restored.Placements, Is.Empty);
        }

        [Test]
        public void 同じ版に知らない項目が増えていても読める()
        {
            Assert.That(Describe(Read("{ \"version\": 1, \"room\": \"test\", \"memo\": \"\", \"placements\": [] }")), Is.EqualTo(Describe(Initial)));
        }
    }
}
