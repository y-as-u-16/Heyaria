using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    public class BlockerTests
    {
        // 入口は左端、行き先は右端の、奥行き 1 マスの廊下
        private static readonly Room Corridor = Walled(6, 1);

        [Test]
        public void 通れる部屋ではふさいでいる家具は無い()
        {
            var layout = Layout(Walled(4, 3), Place("a", Box, 2, 2));

            Assert.That(PlacementRules.FindBlockers(layout, "a"), Is.Empty);
        }

        [Test]
        public void 通り道をふさいだ家具だけを返す()
        {
            var layout = Layout(Walled(4, 2), Place("wall", new Furniture("tall", "棚", 1, 2), 2, 1), Place("other", Box, 4, 1));

            Assert.That(PlacementRules.FindBlockers(layout), Is.EqualTo(new[] { "wall" }));
        }

        [Test]
        public void 関係の無い家具を後から動かしてもふさいだ家具を返す()
        {
            var layout = Layout(Walled(4, 2), Place("wall", new Furniture("tall", "棚", 1, 2), 2, 1), Place("other", Box, 4, 1));

            Assert.That(PlacementRules.FindBlockers(layout, "other"), Is.EqualTo(new[] { "wall" }));
        }

        [Test]
        public void 二つ並んでふさいだときは最後に動かした方を返す([Values("a", "b")] string lastMoved)
        {
            var layout = Layout(Walled(4, 2), Place("a", Box, 2, 1), Place("b", Box, 2, 2));

            Assert.That(PlacementRules.FindBlockers(layout, lastMoved), Is.EqualTo(new[] { lastMoved }));
        }

        [Test]
        public void 一つどけても通れないときは両方を返す()
        {
            var layout = Layout(Corridor, Place("a", Box, 2, 1), Place("b", Box, 4, 1));

            Assert.That(PlacementRules.FindBlockers(layout, "a"), Is.EquivalentTo(new[] { "a", "b" }));
        }

        [Test]
        public void 行き先を別々の家具でふさいだら両方を返す()
        {
            var map = new RoomMap(new[] { "#######", "#.....#", "#######" });
            var goals = new[] { new PassageGoal("left", "左の窓", new[] { new GridPoint(1, 1) }), new PassageGoal("right", "右の窓", new[] { new GridPoint(5, 1) }) };
            var room = new Room("test", "テスト", map, 1, new GridPoint(3, 1), goals);

            var blockers = PlacementRules.FindBlockers(Layout(room, Place("a", Box, 2, 1), Place("b", Box, 4, 1)));

            Assert.That(blockers, Is.EquivalentTo(new[] { "a", "b" }));
        }

        [Test]
        public void またいで歩ける家具は返さない()
        {
            var layout = Layout(Corridor, Place("cushion", Cushion, 2, 1), Place("a", Box, 3, 1));

            Assert.That(PlacementRules.FindBlockers(layout, "cushion"), Is.EqualTo(new[] { "a" }));
        }

        [Test]
        public void 入口をふさいだ家具を返す()
        {
            var layout = Layout(Corridor, Place("a", Box, 1, 1));

            Assert.That(PlacementRules.FindBlockers(layout, "a"), Is.EqualTo(new[] { "a" }));
        }
    }
}
