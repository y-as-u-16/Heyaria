using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using static Heyaria.View.Tests.ViewTestRooms;

namespace Heyaria.View.Tests
{
    /// <summary>重なった家具の高さと、画面に見えているとおりの選び方。</summary>
    public class FurnitureStackTests
    {
        private static FurnitureSolids Real => new FurnitureSolids(SampleRoom.Looks[0].Furniture);

        [Test]
        public void 重なったら小さい方が大きい方の上に浮く()
        {
            var stack = new FurnitureStack(Layout(Place("box", Box, 3, 2), Place("sofa", Sofa, 2, 2), Place("far", Box, 5, 5)), FurnitureSolids.Boxes);

            Assert.That(stack.BaseOf("sofa"), Is.Zero);
            Assert.That(stack.BaseOf("box"), Is.EqualTo(FurnitureShape.HeightOf(Sofa)));
            Assert.That(stack.BaseOf("far"), Is.Zero);
        }

        [Test]
        public void 三つ重なっても一つずつ上に積む()
        {
            var stack = new FurnitureStack(Layout(Place("a", Box, 3, 2), Place("b", Box, 3, 2), Place("sofa", Sofa, 2, 2)), FurnitureSolids.Boxes);

            Assert.That(stack.BaseOf("b"), Is.EqualTo(FurnitureShape.HeightOf(Sofa) + FurnitureShape.HeightOf(Box)).Within(0.001f));
        }

        [Test]
        public void ラグの上の家具は浮かない()
        {
            var stack = new FurnitureStack(Layout(Place("rug", Rug, 2, 2), Place("box", Box, 3, 2)), FurnitureSolids.Boxes);

            Assert.That(stack.BaseOf("box"), Is.Zero);
            Assert.That(stack.BaseOf("rug"), Is.Zero);
        }

        [Test]
        public void ラグより大きい家具が乗ってもラグは浮かない()
        {
            var stack = new FurnitureStack(Layout(Place("rug", Rug, 2, 2), Place("bed", Get("bed"), 1, 1)), FurnitureSolids.Boxes);

            Assert.That(stack.BaseOf("rug"), Is.Zero);
        }

        [Test]
        public void ベッドの中に隠れたいすをつかめる()
        {
            var layout = Layout(Place("bed", Get("bed"), 1, 2), Place("chair", Get("chair"), 3, 3));

            var hit = new FurnitureStack(layout, Real).FindHit(Above(layout.Get("chair")), out _);

            Assert.That(hit?.Id, Is.EqualTo("chair"));
        }

        [Test]
        public void 机の下から見えるベッドに触れるとベッドをつかむ()
        {
            var layout = Layout(Place("bed", Get("bed"), 1, 1), Place("table", Get("table"), 2, 4));
            var ray = new Ray(new Vector3(4f, 0.4f, -12f), Vector3.forward);

            Assert.That(new FurnitureStack(layout, FurnitureSolids.Boxes).FindHit(ray, out _)?.Id, Is.EqualTo("table"), "箱とみなすと、手前の机になる");
            Assert.That(new FurnitureStack(layout, Real).FindHit(ray, out var point)?.Id, Is.EqualTo("bed"));
            Assert.That(point.z, Is.EqualTo(-4f).Within(0.5f), "ベッドの手前の面に当たる");
        }

        [Test]
        public void 机の脚の間の床に触れると机をつかむ()
        {
            var table = Place("table", Get("table"), 2, 2);
            var ray = UnderTable(table);
            Assert.That(Real.DistanceTo(table, 0f, ray), Is.Null, "脚にも天板にも当たらない線");

            Assert.That(new FurnitureStack(Layout(table), Real).FindHit(ray, out _)?.Id, Is.EqualTo("table"));
        }

        [TestCase(Rotation.Deg0, 0f, -1f)]
        [TestCase(Rotation.Deg90, -1f, 0f)]
        [TestCase(Rotation.Deg180, 0f, 1f)]
        [TestCase(Rotation.Deg270, 1f, 0f)]
        public void 回したソファは背もたれの側が高い(Rotation rotation, float frontX, float frontZ)
        {
            var sofa = Place("sofa", Get("sofa"), 1, 1, rotation);
            var front = new Vector3(frontX, 0f, frontZ);

            var toBack = Real.DistanceTo(sofa, 0f, Down(sofa, front * -0.8f));
            var toSeat = Real.DistanceTo(sofa, 0f, Down(sofa, front * 0.4f));

            Assert.That(toBack, Is.Not.Null);
            Assert.That(toSeat, Is.GreaterThan(toBack.Value + 0.3f));
        }

        [Test]
        public void ランプの柱の横に触れてもランプをつかむ()
        {
            var lamp = Place("lamp", Get("lamp"), 3, 3);
            var ray = new Ray(BoardSpace.CenterOf(lamp.Footprint) + new Vector3(0.4f, 0.9f, -5f), Vector3.forward);
            Assert.That(Real.DistanceTo(lamp, 0f, ray), Is.Null, "柱には当たらない線");

            Assert.That(new FurnitureStack(Layout(lamp), Real).FindHit(ray, out _)?.Id, Is.EqualTo("lamp"));
        }

        [Test]
        public void 机の下に見えるラグに触れるとラグをつかむ()
        {
            var table = Place("table", Get("table"), 2, 2);
            var ray = UnderTable(table);

            Assert.That(new FurnitureStack(Layout(Place("rug", Get("rug"), 1, 2), table), Real).FindHit(ray, out _)?.Id, Is.EqualTo("rug"));
        }

        [Test]
        public void 家具の無い所では何もつかまない()
        {
            var layout = Layout(Place("sofa", Get("sofa"), 1, 1));

            Assert.That(new FurnitureStack(layout, Real).FindHit(new Ray(new Vector3(3f, 10f, -5.5f), Vector3.down), out _), Is.Null);
        }

        private static Ray Above(PlacedFurniture item) => Down(item, Vector3.zero);

        private static Ray Down(PlacedFurniture item, Vector3 offset) => new Ray(BoardSpace.CenterOf(item.Footprint) + offset + Vector3.up * 10f, Vector3.down);

        private static Ray UnderTable(PlacedFurniture table) => new Ray(BoardSpace.CenterOf(table.Footprint) + new Vector3(0f, 0.6f, -3f), new Vector3(0f, -0.6f, 3f));

        private static Furniture Get(string id)
        {
            Assert.That(SampleRoom.Catalog.TryGet(id, out var furniture), Is.True);
            return furniture;
        }
    }
}
