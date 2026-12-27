using System;
using System.Collections.Generic;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    public class RoomLayoutTests
    {
        [Test]
        public void 移動すると新しい配置が返り元の配置は変わらない()
        {
            var before = Layout(Walled(10, 10), Place("a", Sofa, 1, 1), Place("b", Box, 5, 5));

            var after = before.Move("a", new GridPoint(4, 2));

            Assert.That(after.Get("a").Position, Is.EqualTo(new GridPoint(4, 2)));
            Assert.That(before.Get("a").Position, Is.EqualTo(new GridPoint(1, 1)));
            Assert.That(after.Get("b"), Is.SameAs(before.Get("b")));
        }

        [Test]
        public void 重なる場所へも移動でき判定は別に行う()
        {
            var layout = Layout(Walled(5, 5), Place("a", Box, 1, 1)).Move("a", new GridPoint(0, 0));

            Assert.That(layout.Get("a").Position, Is.EqualTo(new GridPoint(0, 0)));
        }

        [TestCase(TurnDirection.Clockwise, Rotation.Deg90)]
        [TestCase(TurnDirection.CounterClockwise, Rotation.Deg270)]
        public void 回すと幅と奥行きが入れ替わり中心がほぼ保たれる(TurnDirection direction, Rotation expected)
        {
            var before = Layout(Walled(10, 10), Place("a", Bed, 3, 4));

            var after = before.Turn("a", direction).Get("a");

            Assert.That(after.Rotation, Is.EqualTo(expected));
            Assert.That(after.Footprint, Is.EqualTo(new CellRect(new GridPoint(4, 3), 3, 5)));
            Assert.That(before.Get("a").Rotation, Is.EqualTo(Rotation.Deg0));
        }

        [TestCase(TurnDirection.Clockwise)]
        [TestCase(TurnDirection.CounterClockwise)]
        public void 幅と奥行きの差が奇数でも4回まわすと元に戻る(TurnDirection direction)
        {
            var original = Layout(Walled(10, 10), Place("a", new Furniture("desk", "机", 4, 1), 3, 4));

            var layout = original;
            for (var i = 0; i < 4; i++) layout = layout.Turn("a", direction);

            Assert.That(layout.Get("a").Footprint, Is.EqualTo(original.Get("a").Footprint));
            Assert.That(layout.Get("a").Rotation, Is.EqualTo(Rotation.Deg0));
        }

        [Test]
        public void 大きさか位置が違う範囲は等しくない()
        {
            var rect = new CellRect(new GridPoint(1, 1), 2, 3);

            Assert.That(rect, Is.EqualTo(new CellRect(new GridPoint(1, 1), 2, 3)));
            Assert.That(rect, Is.Not.EqualTo(new CellRect(new GridPoint(1, 1), 2, 4)));
            Assert.That(rect, Is.Not.EqualTo(new CellRect(new GridPoint(1, 1), 1, 3)));
            Assert.That(rect, Is.Not.EqualTo(new CellRect(new GridPoint(1, 2), 2, 3)));
        }

        [Test]
        public void 置いていない家具を指定するとエラーになる()
        {
            var layout = Layout(Walled(5, 5), Place("a", Box, 1, 1));

            Assert.That(() => layout.Get("x"), Throws.TypeOf<ArgumentException>().With.Message.Contains("x"));
            Assert.That(() => layout.Move("x", new GridPoint(1, 1)), Throws.TypeOf<ArgumentException>());
            Assert.That(() => layout.Turn("x", TurnDirection.Clockwise), Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void 渡した一覧をあとから変えても配置は変わらない()
        {
            var source = new List<PlacedFurniture> { Place("a", Box, 1, 1) };
            var layout = new RoomLayout(Walled(5, 5), source);

            source.Clear();

            Assert.That(layout.Placements.Count, Is.EqualTo(1));
        }
    }
}
