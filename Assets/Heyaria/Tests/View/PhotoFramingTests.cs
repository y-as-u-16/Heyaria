using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Heyaria.View.Tests
{
    public class PhotoFramingTests
    {
        private const float Tolerance = 0.5f;

        private static readonly Vector2 Image = new Vector2(1000f, 1200f);
        private static readonly Rect Area = new Rect(50f, 100f, 900f, 800f);

        // 低い壁に囲まれた床と、奥の高い壁
        private static readonly Bounds[] Room =
        {
            new Bounds(new Vector3(8f, 0.3f, -7f), new Vector3(16f, 0.6f, 14f)),
            new Bounds(new Vector3(8f, 1.7f, -0.5f), new Vector3(16f, 3.4f, 1f)),
        };

        [Test]
        public void どの向きから見ても決めた範囲にちょうど収まりほぼ真ん中に来る([Values(0f, 45f, 90f, 200f)] float yaw, [Values(35f, 58f, 89f)] float pitch)
        {
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            var area = PhotoFraming.SlopesOf(Area, Image, OrbitCamera.FieldOfView);

            var points = PixelsOf(PhotoFraming.PositionFor(Room, rotation, area), rotation);

            var min = new Vector2(points.Min(point => point.x), points.Min(point => point.y));
            var max = new Vector2(points.Max(point => point.x), points.Max(point => point.y));
            Assert.That(min.x, Is.GreaterThan(Area.xMin - Tolerance));
            Assert.That(min.y, Is.GreaterThan(Area.yMin - Tolerance));
            Assert.That(max.x, Is.LessThan(Area.xMax + Tolerance));
            Assert.That(max.y, Is.LessThan(Area.yMax + Tolerance));
            Assert.That(Mathf.Min(Area.width - (max.x - min.x), Area.height - (max.y - min.y)), Is.EqualTo(0f).Within(Tolerance), "縦か横は端まで使う");
            Assert.That(Vector2.Distance((min + max) / 2f, Area.center), Is.LessThan(Image.y * 0.08f));
        }

        private static List<Vector2> PixelsOf(Vector3 position, Quaternion rotation)
        {
            var camera = new GameObject("Camera").AddComponent<Camera>();
            try
            {
                camera.transform.SetPositionAndRotation(position, rotation);
                camera.fieldOfView = OrbitCamera.FieldOfView;
                camera.aspect = Image.x / Image.y;
                return Room.SelectMany(part => Enumerable.Range(0, 8).Select(corner => part.min + Vector3.Scale(part.size, new Vector3(corner & 1, corner >> 1 & 1, corner >> 2))))
                    .Select(corner => Vector2.Scale(camera.WorldToViewportPoint(corner), Image)).ToList();
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
            }
        }
    }
}
