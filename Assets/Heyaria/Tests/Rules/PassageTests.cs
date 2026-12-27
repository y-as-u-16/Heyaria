using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    public class PassageTests
    {
        [Test]
        public void 家具で道をふさぐと行けない行き先が返る()
        {
            var layout = Layout(Walled(3, 5), Place("a", Sofa, 1, 3));

            var report = PlacementRules.Inspect(layout, "a");

            Assert.That(report.IsPassable, Is.False);
            Assert.That(report.BlockedGoals.Single().Id, Is.EqualTo("window"));
        }

        [Test]
        public void 通れなくても重なりが無ければ置ける()
        {
            var report = PlacementRules.Inspect(Layout(Walled(3, 5), Place("a", Sofa, 1, 3)), "a");

            Assert.That(report.CanPlace, Is.True);
        }

        [TestCase(1, 1, true)]
        [TestCase(2, 2, true)]
        [TestCase(1, 2, false)]
        [TestCase(2, 3, false)]
        [TestCase(3, 2, true)]
        public void すき間が通路の幅ちょうどなら通れ1マス狭いと通れない(int gap, int passageWidth, bool expected)
        {
            var layout = Layout(Walled(3 + gap, 9, passageWidth), Place("a", Sofa, 1, 5));

            Assert.That(PlacementRules.InspectAll(layout).IsPassable, Is.EqualTo(expected));
        }

        [Test]
        public void 幅2以上でも入口から斜めにしか行けない場所へは通れない()
        {
            var goals = new[]
            {
                new PassageGoal("here", "手前", new[] { new GridPoint(4, 4) }),
                new PassageGoal("diagonal", "斜め", new[] { new GridPoint(0, 0) }),
            };
            var floor = Enumerable.Repeat(".....", 5).ToArray();
            var room = new Room("r", "部屋", new RoomMap(floor), 2, new GridPoint(2, 2), goals);
            var layout = Layout(room, Place("a", Box, 3, 1), Place("b", Box, 1, 3));

            var report = PlacementRules.InspectAll(layout);

            Assert.That(report.BlockedGoals.Select(g => g.Id), Is.EqualTo(new[] { "diagonal" }));
        }

        [Test]
        public void 斜めのすき間は通れない()
        {
            var layout = Layout(Walled(2, 2), Place("a", Box, 2, 1), Place("b", Box, 1, 2));

            Assert.That(PlacementRules.InspectAll(layout).IsPassable, Is.False);
        }

        [Test]
        public void ラグとクッションはまたいで通れる()
        {
            var underRug = Layout(Walled(3, 5), Place("rug", Rug, 1, 3));
            var underCushion = Layout(Walled(1, 5), Place("cushion", Cushion, 1, 3));

            Assert.That(PlacementRules.InspectAll(underRug).IsPassable, Is.True);
            Assert.That(PlacementRules.InspectAll(underCushion).IsPassable, Is.True);
        }

        [Test]
        public void 梁の下は通れる()
        {
            var room = FromMap(new GridPoint(0, 0), new GridPoint(2, 0), 1, ".b.");

            Assert.That(PlacementRules.InspectAll(Layout(room)).IsPassable, Is.True);
        }

        [TestCase(1, 1)]
        [TestCase(5, 5)]
        public void 入口か行き先に家具を置くと通れない(int x, int y)
        {
            var layout = Layout(Walled(5, 5), Place("a", Box, x, y));

            Assert.That(PlacementRules.InspectAll(layout).IsPassable, Is.False);
        }

        [Test]
        public void 行き先のマスは1つでも行ければよい()
        {
            var goal = new PassageGoal("window", "窓", new[] { new GridPoint(1, 0), new GridPoint(3, 0) });
            var room = new Room("r", "部屋", new RoomMap(new[] { "...." }), 1, new GridPoint(0, 0), new[] { goal });

            Assert.That(PlacementRules.InspectAll(Layout(room, Place("a", Box, 2, 0))).IsPassable, Is.True);
            Assert.That(PlacementRules.InspectAll(Layout(room, Place("a", Box, 1, 0))).IsPassable, Is.False);
        }

        [Test]
        public void 行けない行き先だけが返る()
        {
            var goals = new[]
            {
                new PassageGoal("near", "近い窓", new[] { new GridPoint(1, 0) }),
                new PassageGoal("far", "遠い窓", new[] { new GridPoint(3, 0) }),
            };
            var room = new Room("r", "部屋", new RoomMap(new[] { "...." }), 1, new GridPoint(0, 0), goals);

            var report = PlacementRules.InspectAll(Layout(room, Place("a", Box, 2, 0)));

            Assert.That(report.BlockedGoals.Select(g => g.Id), Is.EqualTo(new[] { "far" }));
        }
    }
}
