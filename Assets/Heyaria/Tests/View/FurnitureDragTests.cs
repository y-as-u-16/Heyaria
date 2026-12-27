using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using static Heyaria.View.Tests.ViewTestRooms;

namespace Heyaria.View.Tests
{
    public class FurnitureDragTests
    {
        private static readonly RoomMap Map = Layout().Room.Map;
        private static readonly Vector3 Grabbed = new Vector3(2.9f, 1f, -2.2f);

        [Test]
        public void つかんだ点からのずれの分だけマスに吸着して動く()
        {
            var drag = StartDrag();

            drag.MoveTo(Grabbed + new Vector3(1.8f, 0f, -0.9f));

            Assert.That(drag.Position, Is.EqualTo(new GridPoint(4, 3)));
        }

        [Test]
        public void 半マスのあたりで指が震えても行き来しない()
        {
            var drag = StartDrag();

            drag.MoveTo(Grabbed + new Vector3(0.55f, 0f, 0f));
            Assert.That(drag.Position.X, Is.EqualTo(2));

            drag.MoveTo(Grabbed + new Vector3(0.65f, 0f, 0f));
            Assert.That(drag.Position.X, Is.EqualTo(3));

            drag.MoveTo(Grabbed + new Vector3(0.45f, 0f, 0f));
            Assert.That(drag.Position.X, Is.EqualTo(3));
        }

        [TestCase(-1e9f, 1e9f, 0, 0)]
        [TestCase(1e9f, -1e9f, 5, 6)]
        public void 部屋の外へ引っぱっても間取りの端で止まる(float x, float z, int expectedX, int expectedY)
        {
            var drag = StartDrag();

            drag.MoveTo(Grabbed + new Vector3(x, 0f, z));

            Assert.That(drag.Position, Is.EqualTo(new GridPoint(expectedX, expectedY)));
        }

        private static FurnitureDrag StartDrag() => new FurnitureDrag(Place("sofa", Sofa, 2, 2), Grabbed, Map);
    }
}
