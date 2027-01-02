using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    public class PlacementRulesTests
    {
        [Test]
        public void 空いている床には置ける()
        {
            var report = PlacementRules.Inspect(Layout(Walled(6, 6), Place("a", Bed, 1, 2)), "a");

            Assert.That(report.CanPlace, Is.True);
            Assert.That(report.Overlaps, Is.Empty);
            Assert.That(report.IsPassable, Is.True);
        }

        [TestCase(1, 1)]
        [TestCase(2, 1)]
        [TestCase(1, 4)]
        [TestCase(2, 4)]
        public void 壁にぴったり接しても重ならない(int x, int y)
        {
            Assert.That(PlacementRules.Inspect(Layout(Walled(6, 6), Place("a", Bed, x, y)), "a").Overlaps, Is.Empty);
        }

        [TestCase(0, 2, 3)]
        [TestCase(3, 2, 3)]
        [TestCase(1, 0, 5)]
        [TestCase(1, 5, 5)]
        public void 壁に1マスでも入ると壁と重なる(int x, int y, int cells)
        {
            var report = PlacementRules.Inspect(Layout(Walled(6, 6), Place("a", Bed, x, y)), "a");

            Assert.That(report.CanPlace, Is.False);
            var overlap = report.Overlaps.Single();
            Assert.That(overlap.Kind, Is.EqualTo(OverlapKind.Wall));
            Assert.That(overlap.PlacementId, Is.EqualTo("a"));
            Assert.That(overlap.OtherPlacementId, Is.Null);
            Assert.That(overlap.Cells.Count, Is.EqualTo(cells));
        }

        [TestCase(-1, 1)]
        [TestCase(1, -1)]
        [TestCase(8, 1)]
        [TestCase(1, 8)]
        [TestCase(int.MaxValue, int.MaxValue)]
        [TestCase(int.MinValue, int.MinValue)]
        public void 間取りの範囲の外は部屋の外になる(int x, int y)
        {
            var overlaps = PlacementRules.Inspect(Layout(Walled(6, 6), Place("a", Box, x, y)), "a").Overlaps;

            Assert.That(overlaps.Single().Kind, Is.EqualTo(OverlapKind.OutsideRoom));
            Assert.That(overlaps.Single().Cells, Is.EqualTo(new[] { new GridPoint(x, y) }));
        }

        [Test]
        public void 座標の上限をまたぐ大きな家具も部屋の外になる()
        {
            var layout = Layout(Walled(6, 6), Place("a", Bed, int.MaxValue - 1, int.MaxValue - 1), Place("b", Box, 1, 1));

            var overlap = PlacementRules.Inspect(layout, "a").Overlaps.Single();

            Assert.That(overlap.Kind, Is.EqualTo(OverlapKind.OutsideRoom));
            Assert.That(overlap.Cells.Count, Is.EqualTo(15));
        }

        [Test]
        public void 間取りの空白のマスは部屋の外になる()
        {
            var room = FromMap(new GridPoint(1, 0), new GridPoint(2, 0), 1, " .. ");

            var overlaps = PlacementRules.Inspect(Layout(room, Place("a", Box, 3, 0)), "a").Overlaps;

            Assert.That(overlaps.Single().Kind, Is.EqualTo(OverlapKind.OutsideRoom));
        }

        [TestCase(4, 3)]
        [TestCase(1, 4)]
        public void 家具にぴったり接しても重ならない(int x, int y)
        {
            var layout = Layout(Walled(8, 8), Place("a", Sofa, 1, 3), Place("b", Sofa, x, y));

            Assert.That(PlacementRules.Inspect(layout, "a").Overlaps, Is.Empty);
            Assert.That(PlacementRules.Inspect(layout, "b").Overlaps, Is.Empty);
        }

        [Test]
        public void 重なった家具それぞれの相手とマスが分かる()
        {
            var layout = Layout(Walled(8, 8), Place("a", Sofa, 2, 3), Place("b", Box, 2, 3), Place("c", Sofa, 4, 3));

            var overlaps = PlacementRules.Inspect(layout, "a").Overlaps;

            Assert.That(overlaps.Select(o => o.Kind), Is.All.EqualTo(OverlapKind.Furniture));
            Assert.That(overlaps.Select(o => o.OtherPlacementId), Is.EqualTo(new[] { "b", "c" }));
            Assert.That(overlaps[0].Cells, Is.EqualTo(new[] { new GridPoint(2, 3) }));
            Assert.That(overlaps[1].Cells, Is.EqualTo(new[] { new GridPoint(4, 3) }));
        }

        [Test]
        public void 壁と家具に同時に重なると両方の理由が返る()
        {
            var layout = Layout(Walled(6, 6), Place("a", Sofa, 0, 2), Place("b", Box, 2, 2));

            var kinds = PlacementRules.Inspect(layout, "a").Overlaps.Select(o => o.Kind);

            Assert.That(kinds, Is.EqualTo(new[] { OverlapKind.Wall, OverlapKind.Furniture }));
        }

        [Test]
        public void 全体を調べると重なった両方の家具が返る()
        {
            var layout = Layout(Walled(6, 6), Place("a", Box, 2, 2), Place("b", Box, 2, 2), Place("c", Box, 4, 4));

            var report = PlacementRules.InspectAll(layout);

            Assert.That(report.Overlaps.Select(o => o.PlacementId), Is.EqualTo(new[] { "a", "b" }));
        }

        [Test]
        public void ラグは家具の下に敷けるがラグ同士は重ねられない()
        {
            var layout = Layout(Walled(8, 8), Place("rug1", Rug, 2, 2), Place("sofa", Sofa, 2, 2), Place("rug2", Rug, 4, 3));

            Assert.That(PlacementRules.Inspect(layout, "sofa").Overlaps, Is.Empty);
            Assert.That(PlacementRules.Inspect(layout, "rug1").Overlaps.Single().OtherPlacementId, Is.EqualTo("rug2"));
        }

        [Test]
        public void ラグも壁とは重ねられない()
        {
            var layout = Layout(Walled(8, 8), Place("rug", Rug, 0, 2));

            Assert.That(PlacementRules.Inspect(layout, "rug").Overlaps.Single().Kind, Is.EqualTo(OverlapKind.Wall));
        }

        [Test]
        public void 梁の下には背の高い家具だけ置けない()
        {
            var room = FromMap(new GridPoint(0, 0), new GridPoint(4, 2), 1, ".....", ".bb..", ".....");
            var layout = Layout(room, Place("fridge", Fridge, 2, 0), Place("sofa", Sofa, 0, 1));

            var overlap = PlacementRules.Inspect(layout, "fridge").Overlaps.First();

            Assert.That(overlap.Kind, Is.EqualTo(OverlapKind.Beam));
            Assert.That(overlap.Cells, Is.EqualTo(new[] { new GridPoint(2, 1) }));
            Assert.That(PlacementRules.Inspect(layout, "sofa").Overlaps.Select(o => o.Kind), Is.EqualTo(new[] { OverlapKind.Furniture }));
        }

        [Test]
        public void 回したとき壁と重なる()
        {
            var layout = Layout(Walled(8, 8), Place("a", Sofa, 3, 1));

            var turned = layout.Turn("a", TurnDirection.Clockwise);

            Assert.That(PlacementRules.Inspect(layout, "a").CanPlace, Is.True);
            Assert.That(PlacementRules.Inspect(turned, "a").Overlaps.Single().Kind, Is.EqualTo(OverlapKind.Wall));
        }

        [Test]
        public void 回したとき家具と重なる()
        {
            var layout = Layout(Walled(8, 8), Place("a", Sofa, 3, 4), Place("b", Box, 4, 5));

            var turned = layout.Turn("a", TurnDirection.Clockwise);

            Assert.That(PlacementRules.Inspect(layout, "a").CanPlace, Is.True);
            Assert.That(PlacementRules.Inspect(turned, "a").Overlaps.Single().OtherPlacementId, Is.EqualTo("b"));
        }

        [Test]
        public void そのまま回せる所ではずらさない()
        {
            var layout = Layout(Walled(8, 8), Place("a", Sofa, 3, 4));

            var succeeded = PlacementRules.TryTurnNearby(layout, "a", TurnDirection.Clockwise, out var turned);

            Assert.That(succeeded, Is.True);
            Assert.That(turned.Get("a").Position, Is.EqualTo(layout.Turn("a", TurnDirection.Clockwise).Get("a").Position));
        }

        [Test]
        public void 回して壁に当たるときは近くの置ける場所へずらす()
        {
            var layout = Layout(Walled(8, 8), Place("a", Sofa, 3, 1));

            var succeeded = PlacementRules.TryTurnNearby(layout, "a", TurnDirection.Clockwise, out var turned);

            Assert.That(succeeded, Is.True);
            Assert.That(turned.Get("a").Footprint, Is.EqualTo(new CellRect(new GridPoint(4, 1), 1, 3)));
        }

        [Test]
        public void またいで歩けるクッションも家具とは重ねられない()
        {
            var layout = Layout(Walled(5, 5), Place("cushion", Cushion, 2, 2), Place("box", Box, 2, 2));

            Assert.That(PlacementRules.Inspect(layout, "cushion").Overlaps.Single().OtherPlacementId, Is.EqualTo("box"));
        }

        [Test]
        public void 回すときは家具でふさがった候補を飛ばす()
        {
            var layout = Layout(Walled(8, 8), Place("a", Sofa, 3, 1), Place("b", Box, 4, 2));

            var succeeded = PlacementRules.TryTurnNearby(layout, "a", TurnDirection.Clockwise, out var turned);

            Assert.That(succeeded, Is.True);
            Assert.That(turned.Get("a").Position, Is.EqualTo(new GridPoint(3, 1)));
        }

        [Test]
        public void 背の高い家具を回すときは梁の下を避ける()
        {
            var room = FromMap(new GridPoint(0, 2), new GridPoint(4, 2), 1, "bb...", "bb...", ".....");
            var layout = Layout(room, Place("a", Fridge, 0, 0));

            var succeeded = PlacementRules.TryTurnNearby(layout, "a", TurnDirection.Clockwise, out var turned);

            Assert.That(succeeded, Is.True);
            Assert.That(turned.Get("a").Position, Is.EqualTo(new GridPoint(2, 0)));
        }

        [Test]
        public void 同じ近さなら左を先に選ぶ()
        {
            var room = FromMap(new GridPoint(1, 0), new GridPoint(3, 0), 1, "#.#.#", "#.#.#", "#.#.#", "#...#");
            var layout = Layout(room, Place("a", Sofa, 1, 1));

            PlacementRules.TryTurnNearby(layout, "a", TurnDirection.Clockwise, out var turned);

            Assert.That(turned.Get("a").Position, Is.EqualTo(new GridPoint(1, 0)));
        }

        [Test]
        public void 同じ近さなら手前を先に選ぶ()
        {
            var map = new[] { "#.#", "#.#", "#.#", "###", "#.#", "#.#", "#.#" };
            var room = FromMap(new GridPoint(1, 0), new GridPoint(1, 2), 1, map);
            var layout = Layout(room, Place("a", Sofa, 0, 3));

            PlacementRules.TryTurnNearby(layout, "a", TurnDirection.Clockwise, out var turned);

            Assert.That(turned.Get("a").Position, Is.EqualTo(new GridPoint(1, 4)));
        }

        [TestCase(4, true)]
        [TestCase(5, false)]
        public void 回すときにずらすのは4マスまで(int distance, bool isReached)
        {
            // 縦長の空きは右端だけ。回した直後の位置 (2, 0) から distance マス右にある
            var corridor = new string('.', 2 + distance + 1);
            var wall = new string('#', 2 + distance) + ".";
            var room = FromMap(new GridPoint(0, 1), new GridPoint(1, 1), 1, wall, corridor, wall);
            var layout = Layout(room, Place("a", Sofa, 1, 1));

            var succeeded = PlacementRules.TryTurnNearby(layout, "a", TurnDirection.Clockwise, out var turned);

            Assert.That(succeeded, Is.True);
            if (isReached) Assert.That(turned.Get("a").Position, Is.EqualTo(new GridPoint(2 + distance, 0)));
            else Assert.That(turned.Get("a").Rotation, Is.EqualTo(Rotation.Deg180), "届かなければ、反対に向ける");
        }

        [Test]
        public void 横に向けられない細い所では反対に向ける()
        {
            var layout = Layout(Walled(5, 1), Place("a", Sofa, 2, 1));

            Assert.That(PlacementRules.TryTurnNearby(layout, "a", TurnDirection.Clockwise, out var turned), Is.True);

            Assert.That(turned.Get("a").Rotation, Is.EqualTo(Rotation.Deg180));
            Assert.That(turned.Get("a").Position, Is.EqualTo(new GridPoint(2, 1)));
        }

        [Test]
        public void 敷くものは反対に向けても変わらないので回せないことにする()
        {
            var layout = Layout(Walled(5, 2), Place("a", Rug, 2, 1));

            Assert.That(PlacementRules.TryTurnNearby(layout, "a", TurnDirection.Clockwise, out var turned), Is.False);

            Assert.That(turned, Is.SameAs(layout));
        }

        [Test]
        public void どの向きでも重なるときは元のまま返す()
        {
            var layout = Layout(Walled(3, 1), Place("a", Sofa, 1, 1), Place("b", Box, 1, 1));

            Assert.That(PlacementRules.TryTurnNearby(layout, "a", TurnDirection.Clockwise, out var turned), Is.False);

            Assert.That(turned, Is.SameAs(layout));
        }
    }
}
