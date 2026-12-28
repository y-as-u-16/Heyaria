using NUnit.Framework;
using UnityEngine;

namespace Heyaria.View.Tests
{
    public class EyeCameraTests
    {
        private static readonly Vector2 Spot = new Vector2(3.5f, 2.5f);

        [Test]
        public void 立つ場所の真上に目がある()
        {
            Assert.That(new EyeCamera(Spot, 0f, ViewTestRooms.Portrait).Position, Is.EqualTo(new Vector3(3.5f, EyeCamera.Height, -2.5f)));
        }

        [TestCase(0f, 0f, 1f)]
        [TestCase(90f, 1f, 0f)]
        [TestCase(180f, 0f, -1f)]
        public void 向きは間取りの上が0度で右回り(float yaw, float x, float z)
        {
            var forward = new EyeCamera(Spot, yaw, ViewTestRooms.Portrait).Rotation * Vector3.forward;

            Assert.That(Vector2.Distance(new Vector2(forward.x, forward.z).normalized, new Vector2(x, z)), Is.LessThan(0.001f));
        }

        [Test]
        public void 指を右へ動かすと左を上へ動かすと下を見る()
        {
            var before = new EyeCamera(Spot, 90f, ViewTestRooms.Portrait);

            var right = before.Looked(new Vector2(100f, 0f));
            var up = before.Looked(new Vector2(0f, 100f));

            Assert.That(right.Yaw, Is.LessThan(before.Yaw));
            Assert.That((up.Rotation * Vector3.forward).y, Is.LessThan((before.Rotation * Vector3.forward).y));
            Assert.That(right.Spot, Is.EqualTo(Spot));
        }

        [TestCase(100000f, EyeCamera.MaxPitch)]
        [TestCase(-100000f, EyeCamera.MinPitch)]
        public void 上下を見すぎてもひっくり返らない(float movement, float expected)
        {
            var looked = new EyeCamera(Spot, 0f, ViewTestRooms.Portrait).Looked(new Vector2(0f, movement));

            Assert.That(Mathf.DeltaAngle(0f, looked.Rotation.eulerAngles.x), Is.EqualTo(expected).Within(0.01f));
        }

        [Test]
        public void 画面を回しても立つ場所と向きは変わらない()
        {
            var before = new EyeCamera(Spot, 30f, ViewTestRooms.Portrait);
            var after = before.Resized(ViewTestRooms.Landscape);

            Assert.That(after.Position, Is.EqualTo(before.Position));
            Assert.That(after.Rotation, Is.EqualTo(before.Rotation));
            Assert.That(after.FieldOfView, Is.LessThan(before.FieldOfView), "横向きは左右が広いので、上下の画角を狭くする");
            Assert.That(Vector3.Angle(after.RayAt(ViewTestRooms.Landscape / 2f).direction, after.Rotation * Vector3.forward), Is.LessThan(0.01f));
        }

        [Test]
        public void 場所を移っても見ている向きは変わらない()
        {
            var before = new EyeCamera(Spot, 30f, ViewTestRooms.Portrait).Looked(new Vector2(0f, 300f));

            Assert.That(before.MovedTo(new Vector2(5f, 4f)).Rotation, Is.EqualTo(before.Rotation));
        }

        [Test]
        public void 画面の中央の線は見ている向きと同じ()
        {
            var camera = new EyeCamera(Spot, 30f, ViewTestRooms.Landscape);

            Assert.That(Vector3.Angle(camera.RayAt(ViewTestRooms.Landscape / 2f).direction, camera.Rotation * Vector3.forward), Is.LessThan(0.01f));
        }
    }
}
