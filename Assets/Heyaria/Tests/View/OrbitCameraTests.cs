using NUnit.Framework;
using UnityEngine;
using static Heyaria.View.Tests.ViewTestRooms;

namespace Heyaria.View.Tests
{
    public class OrbitCameraTests
    {
        private static readonly Bounds Room = new Bounds(new Vector3(8f, 0f, -7f), new Vector3(16f, 0f, 14f));
        private static readonly Vector2[] Screens = { Portrait, Landscape };

        [TestCaseSource(nameof(Screens))]
        public void 始めは部屋の四隅が画面に入る(Vector2 screen)
        {
            var camera = new OrbitCamera(Room, screen);

            foreach (var corner in new[] { new Vector3(0, 0, 0), new Vector3(16, 0, 0), new Vector3(0, 0, -14), new Vector3(16, 0, -14) })
            {
                var point = ToScreen(camera, corner, screen);
                Assert.That(point.x, Is.InRange(0f, screen.x));
                Assert.That(point.y, Is.InRange(0f, screen.y));
            }
        }

        [TestCaseSource(nameof(Screens))]
        public void 見せる範囲に映る点だけを見えると答える(Vector2 screen)
        {
            var area = Rect.MinMaxRect(screen.x * 0.2f, screen.y * 0.3f, screen.x * 0.8f, screen.y * 0.9f);
            var camera = new OrbitCamera(Room, screen).Resized(screen, area);

            for (var x = -10; x <= 26; x += 3)
            {
                for (var z = -24; z <= 10; z += 3)
                {
                    var point = new Vector3(x, 0f, z);
                    if ((Quaternion.Inverse(camera.Rotation) * (point - camera.Position)).z > 0f) Assert.That(camera.Shows(point), Is.EqualTo(area.Contains(ToScreen(camera, point, screen))), point.ToString());
                }
            }

            Assert.That(camera.Shows(camera.Position - camera.Rotation * Vector3.forward), Is.False, "カメラの後ろ");
        }

        [Test]
        public void 画面の向きが変わっても部屋全体が入る()
        {
            var camera = new OrbitCamera(Room, Landscape).Resized(Portrait, WholeOf(Portrait));

            Assert.That(ToScreen(camera, new Vector3(16, 0, -14), Portrait).x, Is.InRange(0f, Portrait.x));
        }

        [Test]
        public void 左右のパネルの間に部屋が収まり回しても拡大しても見ている所は間の中央に残る()
        {
            var area = Rect.MinMaxRect(550f, 0f, 1850f, Landscape.y);

            var camera = new OrbitCamera(Room, Landscape).Resized(Landscape, area);

            foreach (var corner in new[] { new Vector3(0, 0, 0), new Vector3(16, 0, 0), new Vector3(0, 0, -14), new Vector3(16, 0, -14) })
            {
                var point = ToScreen(camera, corner, Landscape);
                Assert.That(point.x, Is.InRange(area.xMin, area.xMax));
                Assert.That(point.y, Is.InRange(area.yMin, area.yMax));
            }

            var turned = camera.Orbited(new Vector2(700f, 100f));
            Assert.That(Vector2.Distance(ToScreen(turned, turned.Pivot, Landscape), area.center), Is.LessThan(0.5f));

            var zoomed = turned.Pinched(PairAround(area.center, 100f), PairAround(area.center, 200f));
            Assert.That(Vector2.Distance(ToScreen(zoomed, zoomed.Pivot, Landscape), area.center), Is.LessThan(0.5f));
            Assert.That(Vector3.Distance(zoomed.Pivot, turned.Pivot), Is.LessThan(0.01f));
            Assert.That(zoomed.Position.y, Is.LessThan(turned.Position.y));
        }

        [Test]
        public void 画面の向きが変わっても回した向きはそのまま残る()
        {
            var camera = new OrbitCamera(Room, Portrait).Orbited(new Vector2(200f, 100f));

            Assert.That(Quaternion.Angle(camera.Resized(Landscape, WholeOf(Landscape)).Rotation, camera.Rotation), Is.LessThan(0.01f));
        }

        [Test]
        public void 画面の線はUnityのカメラと同じになる()
        {
            var camera = new OrbitCamera(Room, Portrait).Orbited(new Vector2(200f, 100f));
            var gameObject = new GameObject("Camera", typeof(Camera));
            var texture = new RenderTexture((int)Portrait.x, (int)Portrait.y, 0);
            try
            {
                var unityCamera = gameObject.GetComponent<Camera>();
                unityCamera.targetTexture = texture;
                unityCamera.fieldOfView = OrbitCamera.FieldOfView;
                unityCamera.transform.SetPositionAndRotation(camera.Position, camera.Rotation);

                var expected = unityCamera.ScreenPointToRay(new Vector3(300f, 2000f)).direction;

                Assert.That(Vector3.Angle(camera.RayAt(new Vector2(300f, 2000f)).direction, expected), Is.LessThan(0.05f));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void 右へなぞると手前の床が右へ動く()
        {
            var camera = new OrbitCamera(Room, Portrait);
            var front = new Vector3(8f, 0f, -14f);

            var turned = camera.Orbited(new Vector2(100f, 0f));

            Assert.That(ToScreen(turned, front, Portrait).x, Is.GreaterThan(ToScreen(camera, front, Portrait).x));
        }

        [Test]
        public void 下へなぞると手前の床が下へ動く()
        {
            var camera = new OrbitCamera(Room, Portrait);
            var front = new Vector3(8f, 0f, -14f);

            var turned = camera.Orbited(new Vector2(0f, -100f));

            Assert.That(ToScreen(turned, front, Portrait).y, Is.LessThan(ToScreen(camera, front, Portrait).y));
        }

        [TestCase(1e6f)]
        [TestCase(-1e6f)]
        public void どれだけなぞっても床の上から見下ろし画面の端まで床に当たる(float distance)
        {
            var camera = new OrbitCamera(Room, Portrait).Orbited(new Vector2(0f, distance));

            Assert.That(camera.Position.y, Is.GreaterThan(0f));
            Assert.That(camera.TryHitFloor(new Vector2(0f, Portrait.y), 0f, out _), Is.True);
        }

        [Test]
        public void 指を広げると近づき指の間の床はそのまま残る()
        {
            var camera = new OrbitCamera(Room, Portrait);
            var center = new Vector2(500f, 1400f);
            camera.TryHitFloor(center, 0f, out var before);

            var zoomed = camera.Pinched(PairAround(center, 100f), PairAround(center, 200f));

            zoomed.TryHitFloor(center, 0f, out var after);
            Assert.That(Vector3.Distance(before, after), Is.LessThan(0.01f));
            Assert.That(zoomed.Position.y, Is.EqualTo(camera.Position.y / 2f).Within(0.01f));
        }

        [Test]
        public void 二本指を同じ幅で動かすと床がついてくる()
        {
            var camera = new OrbitCamera(Room, Portrait);
            var from = new Vector2(600f, 1300f);
            var to = new Vector2(650f, 1350f);
            camera.TryHitFloor(from, 0f, out var before);

            camera.Pinched(PairAround(from, 100f), PairAround(to, 100f)).TryHitFloor(to, 0f, out var after);

            Assert.That(Vector3.Distance(before, after), Is.LessThan(0.01f));
        }

        [Test]
        public void 拡大と縮小には限りがある()
        {
            var camera = new OrbitCamera(Room, Portrait);
            var center = Portrait / 2f;

            var near = camera.Pinched(PairAround(center, 1f), PairAround(center, 100000f));
            var far = camera.Pinched(PairAround(center, 100000f), PairAround(center, 0f));

            Assert.That(near.Position.y, Is.EqualTo(camera.Position.y / OrbitCamera.MaxZoom).Within(0.01f));
            Assert.That(far.Position.y, Is.EqualTo(camera.Position.y / OrbitCamera.MinZoom).Within(0.01f));
        }

        [Test]
        public void ごく小さい部屋でも視点を回している間に距離が変わらない()
        {
            var camera = new OrbitCamera(new Bounds(new Vector3(1.5f, 0f, -1.5f), new Vector3(3f, 0f, 3f)), Landscape);

            var turned = camera.Orbited(new Vector2(10f, 0f));

            Assert.That(turned.Position.y, Is.EqualTo(camera.Position.y).Within(0.001f));
        }

        [TestCaseSource(nameof(Screens))]
        public void いちばん近く低くしても背の高い家具より上にいる(Vector2 screen)
        {
            var camera = new OrbitCamera(Room, screen).Orbited(new Vector2(0f, 1e6f));
            var center = screen / 2f;

            var near = camera.Pinched(PairAround(center, 1f), PairAround(center, 100000f));

            var tall = FurnitureShape.HeightOf(new Heyaria.Rules.Furniture("tall", "棚", 1, 1, isTall: true));
            Assert.That(near.Position.y, Is.GreaterThan(tall + 0.5f));
        }

        [Test]
        public void 二本指で遠くへ動かしても部屋を見失わない()
        {
            var camera = new OrbitCamera(Room, Portrait);
            for (var i = 0; i < 20; i++) camera = camera.Pinched(PairAround(new Vector2(0f, 1300f), 100f), PairAround(new Vector2(1200f, 1300f), 100f));

            for (var i = 0; i < 20; i++) camera = camera.Pinched(PairAround(new Vector2(600f, 100f), 100f), PairAround(new Vector2(600f, 2500f), 100f));

            Assert.That(camera.TryHitFloor(Portrait / 2f, 0f, out var center), Is.True);
            Assert.That(center.x, Is.InRange(Room.min.x - 0.01f, Room.max.x + 0.01f));
            Assert.That(center.z, Is.InRange(Room.min.z - 0.01f, Room.max.z + 0.01f));
        }

        private static Rect WholeOf(Vector2 screen) => new Rect(Vector2.zero, screen);

        private static FingerPair PairAround(Vector2 center, float span)
        {
            return new FingerPair(center - new Vector2(span / 2f, 0f), center + new Vector2(span / 2f, 0f));
        }
    }
}
