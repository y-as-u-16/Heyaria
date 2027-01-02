using System;
using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    /// <summary>小物を足す・しまうルール。</summary>
    public class AccessoryRulesTests
    {
        private static readonly Furniture Plant = new Furniture("plant", "植物", 1, 1, limit: 3);
        private static readonly Furniture Lamp = new Furniture("lamp", "ランプ", 1, 1, isTall: true, limit: 3);
        private static readonly Furniture Mat = new Furniture("mat", "マット", 3, 2, isFlat: true, isWalkable: true, limit: 2);

        [Test]
        public void 空いていれば頼んだマスに置く()
        {
            var layout = Layout(Walled(5, 5), Place("a", Box, 1, 2));

            var result = AccessoryRules.Add(layout, Plant, new GridPoint(3, 3));

            Assert.That(result.Outcome, Is.EqualTo(AddOutcome.Added));
            Assert.That(result.Layout.Get(result.PlacementId).Position, Is.EqualTo(new GridPoint(3, 3)));
            Assert.That(result.Layout.Get(result.PlacementId).Furniture, Is.SameAs(Plant));
            Assert.That(result.Layout.Get("a"), Is.SameAs(layout.Get("a")));
            Assert.That(layout.Placements.Count, Is.EqualTo(1), "元の配置は変わらない");
        }

        [Test]
        public void 持っている数を渡すとその数までしか足せない()
        {
            var one = AccessoryRules.Add(Layout(Walled(5, 5)), Plant, new GridPoint(3, 3), 1);

            Assert.That(one.Outcome, Is.EqualTo(AddOutcome.Added));
            Assert.That(AccessoryRules.Add(one.Layout, Plant, new GridPoint(3, 3), 1).Outcome, Is.EqualTo(AddOutcome.LimitReached));
            Assert.That(AccessoryRules.Add(one.Layout, Plant, new GridPoint(3, 3), 2).Outcome, Is.EqualTo(AddOutcome.Added));
        }

        [Test]
        public void 大きい小物は中心が頼んだマスに来る()
        {
            var result = AccessoryRules.Add(Layout(Walled(7, 7)), Mat, new GridPoint(4, 4));

            Assert.That(result.Layout.Get(result.PlacementId).Footprint.Contains(new GridPoint(4, 4)), Is.True);
            Assert.That(result.Layout.Get(result.PlacementId).Position.X, Is.EqualTo(3));
        }

        [Test]
        public void ふさがっていれば重ならない近くに置く()
        {
            var layout = Layout(Walled(5, 5), Place("a", Box, 3, 3));

            var result = AccessoryRules.Add(layout, Plant, new GridPoint(3, 3));

            var placed = result.Layout.Get(result.PlacementId).Position;
            Assert.That(Math.Abs(placed.X - 3) + Math.Abs(placed.Y - 3), Is.EqualTo(1));
            Assert.That(PlacementRules.InspectAll(result.Layout).CanPlace, Is.True);
        }

        [TestCase(-50, -50)]
        [TestCase(1000, 1000)]
        [TestCase(int.MaxValue, int.MinValue)]
        public void 部屋の外を頼まれても部屋の中に置く(int x, int y)
        {
            var result = AccessoryRules.Add(Layout(Walled(5, 5)), Plant, new GridPoint(x, y));

            Assert.That(result.Outcome, Is.EqualTo(AddOutcome.Added));
            Assert.That(PlacementRules.InspectAll(result.Layout).CanPlace, Is.True);
        }

        [Test]
        public void 見える場所があればそこを先に選ぶ()
        {
            var layout = Layout(Walled(5, 5));

            var result = AccessoryRules.Add(layout, Plant, new GridPoint(3, 3), 3, (added, id) => added.Get(id).Position.X == 5);

            Assert.That(result.Layout.Get(result.PlacementId).Position, Is.EqualTo(new GridPoint(5, 3)));
        }

        [Test]
        public void どこに置いても見えなければ近い場所に置く()
        {
            var result = AccessoryRules.Add(Layout(Walled(5, 5)), Plant, new GridPoint(3, 3), 3, (added, id) => false);

            Assert.That(result.Outcome, Is.EqualTo(AddOutcome.Added));
            Assert.That(result.Layout.Get(result.PlacementId).Position, Is.EqualTo(new GridPoint(3, 3)));
        }

        [Test]
        public void 通り道をふさぐ場所には置かない()
        {
            var room = FromMap(new GridPoint(1, 1), new GridPoint(5, 1), 1, "#######", "#.....#", "###.###", "#######");

            var result = AccessoryRules.Add(Layout(room), Plant, new GridPoint(3, 1));

            Assert.That(result.Layout.Get(result.PlacementId).Position, Is.EqualTo(new GridPoint(3, 2)));
            Assert.That(PlacementRules.InspectAll(result.Layout).IsPassable, Is.True);
        }

        [Test]
        public void すでに通れない部屋でも別の道をふさがずに足す()
        {
            var room = FromMap(new GridPoint(1, 1), new GridPoint(5, 1), 1, "#######", "#.....#", "####.##", "#######");

            var result = AccessoryRules.Add(Layout(room, Place("a", Box, 2, 1)), Plant, new GridPoint(4, 1));

            Assert.That(result.Outcome, Is.EqualTo(AddOutcome.Added));
            Assert.That(result.Layout.Get(result.PlacementId).Position, Is.EqualTo(new GridPoint(4, 2)), "箱をどけたときに、今度は小物がふさいでしまわない場所");
        }

        [Test]
        public void またげる小物は通り道にも置ける()
        {
            var cushion = new Furniture("cushion", "クッション", 1, 1, isWalkable: true, limit: 1);

            var result = AccessoryRules.Add(Layout(Walled(5, 1)), cushion, new GridPoint(3, 1));

            Assert.That(result.Layout.Get(result.PlacementId).Position, Is.EqualTo(new GridPoint(3, 1)));
        }

        [Test]
        public void 背の高い小物は梁の下を避ける()
        {
            var room = FromMap(new GridPoint(1, 1), new GridPoint(3, 1), 1, "#####", "#...#", "#bb.#", "#####");

            var result = AccessoryRules.Add(Layout(room), Lamp, new GridPoint(1, 2));

            Assert.That(result.Layout.Get(result.PlacementId).Position, Is.EqualTo(new GridPoint(2, 1)));
        }

        [Test]
        public void 敷く小物は家具の下に置ける()
        {
            var layout = Layout(Walled(3, 2), Place("a", Sofa, 1, 1));

            var result = AccessoryRules.Add(layout, Mat, new GridPoint(2, 1));

            Assert.That(result.Outcome, Is.EqualTo(AddOutcome.Added));
        }

        [Test]
        public void そのままの向きで入らなければ回して置く()
        {
            var result = AccessoryRules.Add(Layout(Walled(2, 3)), Mat, new GridPoint(1, 1));

            Assert.That(result.Outcome, Is.EqualTo(AddOutcome.Added));
            Assert.That(result.Layout.Get(result.PlacementId).Rotation, Is.EqualTo(Rotation.Deg90));
        }

        [Test]
        public void 置ける場所が無ければ配置を変えずに断る()
        {
            var layout = Layout(Walled(2, 2));

            var result = AccessoryRules.Add(layout, Mat, new GridPoint(1, 1));

            Assert.That(result.Outcome, Is.EqualTo(AddOutcome.NoSpace));
            Assert.That(result.Layout, Is.SameAs(layout));
            Assert.That(result.PlacementId, Is.Null);
        }

        [Test]
        public void どこに置いても通れなくなるなら断る()
        {
            Assert.That(AccessoryRules.Add(Layout(Walled(5, 1)), Plant, new GridPoint(3, 1)).Outcome, Is.EqualTo(AddOutcome.NoSpace));
        }

        [Test]
        public void 上限までは足せて次は断る()
        {
            var layout = AddTimes(Layout(Walled(8, 8)), Plant, 3);
            Assert.That(AccessoryRules.CountOf(layout, Plant), Is.EqualTo(3));
            Assert.That(AccessoryRules.IsFull(layout, Plant), Is.True);

            var result = AccessoryRules.Add(layout, Plant, new GridPoint(4, 4));

            Assert.That(result.Outcome, Is.EqualTo(AddOutcome.LimitReached));
            Assert.That(result.Layout, Is.SameAs(layout));
        }

        [Test]
        public void 上限は種類ごとに数える()
        {
            var layout = AddTimes(Layout(Walled(8, 8)), Plant, 3);

            Assert.That(AccessoryRules.Add(layout, Lamp, new GridPoint(4, 4)).Outcome, Is.EqualTo(AddOutcome.Added));
        }

        [Test]
        public void 部屋のデータで上限を超えていても足せないだけで落ちない()
        {
            var layout = Layout(Walled(8, 8), Enumerable.Range(1, 5).Select(x => Place($"p{x}", Plant, x, 4)).ToArray());

            Assert.That(AccessoryRules.Add(layout, Plant, new GridPoint(4, 4)).Outcome, Is.EqualTo(AddOutcome.LimitReached));
        }

        [Test]
        public void 途中の1つをしまって足しても名前がぶつからない()
        {
            var layout = AddTimes(Layout(Walled(8, 8), Place("plant-1", Box, 1, 8)), Plant, 3);
            var second = layout.Placements.Where(item => item.Furniture == Plant).ElementAt(1).Id;

            var refilled = AddTimes(AccessoryRules.PutAway(layout, second), Plant, 1);

            Assert.That(AccessoryRules.CountOf(refilled, Plant), Is.EqualTo(3));
            Assert.That(refilled.Placements.Select(item => item.Id), Is.Unique);
        }

        [Test]
        public void しまうとその小物だけが無くなる()
        {
            var layout = Layout(Walled(5, 5), Place("a", Plant, 1, 3), Place("b", Plant, 3, 3));

            var after = AccessoryRules.PutAway(layout, "a");

            Assert.That(after.Placements.Select(item => item.Id), Is.EqualTo(new[] { "b" }));
            Assert.That(layout.Placements.Count, Is.EqualTo(2));
        }

        [Test]
        public void 家具はしまえず足せない()
        {
            var layout = Layout(Walled(5, 5), Place("a", Box, 3, 3));

            Assert.That(() => AccessoryRules.PutAway(layout, "a"), Throws.ArgumentException);
            Assert.That(() => AccessoryRules.PutAway(layout, "x"), Throws.ArgumentException);
            Assert.That(() => AccessoryRules.Add(layout, Box, new GridPoint(1, 1)), Throws.ArgumentException);
        }

        private static RoomLayout AddTimes(RoomLayout layout, Furniture accessory, int times)
        {
            for (var i = 0; i < times; i++)
            {
                var result = AccessoryRules.Add(layout, accessory, new GridPoint(4, 4));
                Assert.That(result.Outcome, Is.EqualTo(AddOutcome.Added));
                layout = result.Layout;
            }

            return layout;
        }
    }
}
