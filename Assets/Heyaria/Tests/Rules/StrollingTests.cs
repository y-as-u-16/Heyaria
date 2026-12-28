using System;
using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    public class StrollingTests
    {
        [Test]
        public void 空いた床には立てて壁と家具と部屋の外には立てない()
        {
            var strolling = new Strolling(Layout(Walled(4, 4), Place("box", Box, 2, 2)));

            Assert.That(strolling.CanStandAt(new GridPoint(1, 1)), Is.True);
            Assert.That(strolling.CanStandAt(new GridPoint(2, 2)), Is.False);
            Assert.That(strolling.CanStandAt(new GridPoint(0, 1)), Is.False);
            Assert.That(strolling.CanStandAt(new GridPoint(-1, 9)), Is.False);
        }

        [Test]
        public void ラグとクッションの上と梁の下には立てる()
        {
            var room = FromMap(new GridPoint(1, 1), new GridPoint(3, 1), 1, "#####", "#..b#", "#...#", "#####");
            var strolling = new Strolling(Layout(room, Place("rug", Rug, 1, 1), Place("cushion", Cushion, 1, 1)));

            Assert.That(strolling.CanStandAt(new GridPoint(1, 1)), Is.True);
            Assert.That(strolling.CanStandAt(new GridPoint(3, 1)), Is.True);
        }

        [Test]
        public void 家具のある所を選ぶと近くの空いた床に立つ()
        {
            var strolling = new Strolling(Layout(Walled(4, 1), Place("sofa", Sofa, 1, 1)));

            Assert.That(strolling.TryFindStand(1.5, 1.5, out var cell), Is.True);
            Assert.That(cell, Is.EqualTo(new GridPoint(4, 1)));
        }

        [Test]
        public void 床がすべて家具で埋まっていると立てない()
        {
            var strolling = new Strolling(Layout(Walled(3, 1), Place("sofa", Sofa, 1, 1)));

            Assert.That(strolling.TryFindStand(1.5, 1.5, out _), Is.False);
            Assert.That(strolling.FindRoute(new GridPoint(1, 1), 1.5, 1.5), Is.Empty);
        }

        [Test]
        public void 家具をよけて1マスずつ歩く()
        {
            var strolling = new Strolling(Layout(Walled(3, 3), Place("a", Box, 2, 1), Place("b", Box, 2, 2)));

            var route = strolling.FindRoute(new GridPoint(1, 1), 3.5, 1.5);

            Assert.That(route.First(), Is.EqualTo(new GridPoint(1, 1)));
            Assert.That(route.Last(), Is.EqualTo(new GridPoint(3, 1)));
            Assert.That(route, Has.Count.EqualTo(7));
            Assert.That(route.All(strolling.CanStandAt), Is.True);
            Assert.That(route.Zip(route.Skip(1), (a, b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y)), Is.All.EqualTo(1));
        }

        [Test]
        public void ふさがれて行けない所を選ぶと行ける中でいちばん近い所まで歩く()
        {
            var strolling = new Strolling(Layout(Walled(5, 1), Place("box", Box, 3, 1)));

            Assert.That(strolling.FindRoute(new GridPoint(1, 1), 5.5, 1.5).Last(), Is.EqualTo(new GridPoint(2, 1)));
        }

        [Test]
        public void 今いる所を選ぶと動かない()
        {
            var strolling = new Strolling(Layout(Walled(3, 3)));

            Assert.That(strolling.FindRoute(new GridPoint(2, 2), 2.2, 2.9), Is.EqualTo(new[] { new GridPoint(2, 2) }));
        }

        [Test]
        public void 壁の向こうの部屋の外を選ぶと動かない()
        {
            var strolling = new Strolling(Layout(Walled(3, 3)));

            Assert.That(strolling.FindRoute(new GridPoint(1, 1), 99, -50), Is.EqualTo(new[] { new GridPoint(1, 1) }));
        }

        [TestCase(4.0, 1.5)]
        [TestCase(3.6, 1.5)]
        public void 家具越しに壁を選んでも壁の裏の部屋へは行かない(double x, double y)
        {
            // 左右の部屋は下でつながっていて、左の部屋の壁際は家具でふさがっている
            var room = FromMap(new GridPoint(1, 1), new GridPoint(5, 1), 1, "#######", "#...#.#", "#...#.#", "#...#.#", "#.....#", "#######");
            var furniture = new CellRect(new GridPoint(2, 1), 2, 3).Cells().Select(cell => Place($"box{cell}", Box, cell.X, cell.Y)).ToArray();
            var strolling = new Strolling(Layout(room, furniture));

            var route = strolling.FindRoute(new GridPoint(1, 3), x, y);

            Assert.That(route.Last(), Is.EqualTo(new GridPoint(1, 1)));
        }
    }
}
