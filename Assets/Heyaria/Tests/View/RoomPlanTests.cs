using System.Linq;
using Heyaria.Editor;
using Heyaria.Rules;
using NUnit.Framework;

namespace Heyaria.View.Tests
{
    public class RoomPlanTests
    {
        [Test]
        public void サンプルの部屋の窓は北の壁に開く()
        {
            var windows = new RoomPlan(SampleRoom.Layout.Room).Windows;

            Assert.That(windows.Select(window => window.GoalId), Is.EqualTo(new[] { "win1", "win2" }));
            Assert.That(windows.Select(window => window.Side), Is.All.EqualTo(WallSide.North));
            Assert.That(windows[0].Contains(3.5f, 0.5f) && windows[0].Contains(4.5f, 0.5f), Is.True);
            Assert.That(windows[0].Contains(6.5f, 0.5f), Is.False);
        }

        [TestCase(3, 1, "North", 0, 3.5f, 0.5f)]
        [TestCase(3, 5, "South", 6, 3.5f, 6.5f)]
        [TestCase(1, 3, "West", 0, 0.5f, 3.5f)]
        [TestCase(6, 3, "East", 7, 7.5f, 3.5f)]
        public void 窓は行き先の隣の外壁に開く(int x, int y, string side, int line, float wallX, float wallY)
        {
            var window = WindowsOf(new[] { "########", "#......#", "#......#", "#......#", "#......#", "#......#", "########" }, x, y).Single();

            Assert.That(window.Side.ToString(), Is.EqualTo(side));
            Assert.That(window.Line, Is.EqualTo(line));
            Assert.That(window.Contains(wallX, wallY), Is.True);
            Assert.That(window.Contains(wallX + (window.IsAlongX ? 2f : 0f), wallY + (window.IsAlongX ? 0f : 2f)), Is.False);
        }

        [Test]
        public void 奥行きの違う同じ向きの壁には穴を開けない()
        {
            var window = WindowsOf(new[] { "########", "#......#", "#......#", "#...####", "#...#   ", "#####   " }, 5, 2).Single();

            Assert.That(window.Side, Is.EqualTo(WallSide.South));
            Assert.That(window.Contains(5.5f, 3.5f), Is.True);
            Assert.That(window.Contains(4.8f, 5.5f), Is.False);
        }

        [Test]
        public void 行き先が段差のある壁にまたがっても窓は片方の壁にだけ開く()
        {
            var map = new RoomMap(new[] { "########", "#......#", "#......#", "#...####", "#...#   ", "#####   " });
            var goal = new PassageGoal("window", "窓", new[] { new GridPoint(3, 4), new GridPoint(5, 2) });

            var window = new RoomPlan(new Room("test", "テスト", map, 1, new GridPoint(1, 1), new[] { goal })).Windows.Single();

            Assert.That(window.Line, Is.EqualTo(5));
            Assert.That(window.Contains(3.5f, 5.5f), Is.True);
            Assert.That(window.Contains(5.5f, 5.5f), Is.False);
        }

        [Test]
        public void 角の隣の窓で向きの違う壁を欠けさせない()
        {
            var plan = new RoomPlan(ViewTestRooms.Layout(new[] { "####### ", "#.....##", "#......#", "#......#", "########" }, new GridPoint(6, 2)).Room);

            Assert.That(plan.SideOf(new GridPoint(7, 1)), Is.EqualTo(WallSide.North));
            Assert.That(plan.Windows.Single().Side, Is.EqualTo(WallSide.East));
            Assert.That(plan.IsWindow(7.5f, 2.5f), Is.True);
            Assert.That(plan.IsWindow(7.5f, 1.8f), Is.False);
        }

        private static WindowOpening[] WindowsOf(string[] rows, int x, int y)
        {
            return new RoomPlan(ViewTestRooms.Layout(rows, new GridPoint(x, y)).Room).Windows.ToArray();
        }
    }
}
