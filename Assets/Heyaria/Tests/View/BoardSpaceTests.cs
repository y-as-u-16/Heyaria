using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using static Heyaria.View.Tests.ViewTestRooms;

namespace Heyaria.View.Tests
{
    public class BoardSpaceTests
    {
        [Test]
        public void マスのYは手前へ増える()
        {
            Assert.That(BoardSpace.CenterOf(new CellRect(new GridPoint(2, 3), 4, 2)), Is.EqualTo(new Vector3(4f, 0f, -4f)));
        }

        [TestCase(Rotation.Deg0, 0f, -1f)]
        [TestCase(Rotation.Deg90, -1f, 0f)]
        [TestCase(Rotation.Deg180, 0f, 1f)]
        [TestCase(Rotation.Deg270, 1f, 0f)]
        public void 正面は手前から真上から見て時計回りに回る(Rotation rotation, float x, float z)
        {
            var front = BoardSpace.ToWorld(rotation) * Vector3.back;

            Assert.That(Vector3.Distance(front, new Vector3(x, 0f, z)), Is.LessThan(0.001f));
        }

        [Test]
        public void 間取りは同じ種類の続きごとにまとめ建物の外は除く()
        {
            var blocks = MapBlocks.Split(new RoomMap(new[] { "##..b ", "#    #" })).Select(block => $"{block.Kind} {block.Cells}");

            Assert.That(blocks, Is.EqualTo(new[] { "Wall (0, 0) 2x1", "Floor (2, 0) 2x1", "Beam (4, 0) 1x1", "Wall (0, 1) 1x1", "Wall (5, 1) 1x1" }));
        }

        [Test]
        public void 家具の無い所では何も選ばない()
        {
            var layout = Layout(Place("a", Box, 2, 2));

            var hit = FurnitureShape.FindHit(layout.Placements, new Ray(new Vector3(5f, 10f, -5f), Vector3.down), out _);

            Assert.That(hit, Is.Null);
        }
    }
}
