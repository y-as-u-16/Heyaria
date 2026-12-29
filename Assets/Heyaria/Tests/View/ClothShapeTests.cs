using System.Collections.Generic;
using System.IO;
using System.Linq;
using Heyaria.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Heyaria.View.Tests
{
    /// <summary>ベッドの布とカーテンの、垂れ方としわ。</summary>
    public class ClothShapeTests
    {
        private const float Tolerance = 0.001f;
        private const float HemPlay = 0.06f;
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        [Test]
        public void 布は決めた長さだけ垂れて裾はまっすぐそろわない()
        {
            var made = MeshOf(Cloth());

            var hem = made.vertices.Where(p => p.z < -1f && Mathf.Abs(p.x) < 1f && p.y < 0.55f).Select(p => p.y).ToList();
            Assert.That(hem.Min(), Is.EqualTo(0.4f).Within(HemPlay));
            Assert.That(made.vertices.Where(p => p.x > 1.4f && Mathf.Abs(p.z) < 0.7f).Min(p => p.y), Is.EqualTo(0.4f).Within(HemPlay), "足元");
            Assert.That(BottomsAlong(made).Max() - BottomsAlong(made).Min(), Is.GreaterThan(0.015f));
        }

        [Test]
        public void 垂らさない側は縁の丸みだけで終わり奥にも垂らせる()
        {
            var cloth = Cloth();
            var made = MeshOf(cloth);

            Assert.That(made.vertices.Where(p => p.z > 0.95f && Mathf.Abs(p.x) < 1.2f).Min(p => p.y), Is.EqualTo(cloth.Top - cloth.Radius).Within(HemPlay));
            Assert.That(made.vertices.Where(p => p.x < -1.45f && Mathf.Abs(p.z) < 0.7f).Min(p => p.y), Is.EqualTo(cloth.Top - cloth.Radius).Within(HemPlay), "頭側");

            cloth.BackDrop = 0.5f;
            Assert.That(MeshOf(cloth).vertices.Where(p => p.z > 0.9f && Mathf.Abs(p.x) < 1.2f).Min(p => p.y), Is.EqualTo(cloth.Top - 0.5f).Within(HemPlay), "奥");
        }

        [Test]
        public void 垂れたひだは下ほど深く決めた幅より外へ出ない()
        {
            var cloth = Cloth();
            var front = MeshOf(cloth).vertices.Where(p => Mathf.Abs(p.x) < 1f && p.z < -0.9f).ToList();
            float SpreadOf(float from, float to)
            {
                var depths = front.Where(p => p.y > from && p.y < to).Select(p => p.z).ToList();
                return depths.Max() - depths.Min();
            }

            Assert.That(front.Min(p => p.z), Is.GreaterThanOrEqualTo(cloth.Front - cloth.Fold - Tolerance));
            Assert.That(SpreadOf(0.5f, 0.62f), Is.GreaterThan(SpreadOf(0.65f, 0.78f) * 1.5f));
        }

        [Test]
        public void 布の上の面にはしわがあり面は表を向く()
        {
            var made = MeshOf(Cloth());

            var top = made.vertices.Where(p => Mathf.Abs(p.x) < 1.2f && Mathf.Abs(p.z) < 0.7f).Select(p => p.y).ToList();
            Assert.That(top.Max() - top.Min(), Is.GreaterThan(0.04f));
            Assert.That(made.normals.Select(normal => normal.magnitude), Is.All.EqualTo(1f).Within(Tolerance));
            var faces = made.vertices.Zip(made.normals, (point, normal) => (Point: point, Normal: normal)).ToList();
            var hanging = faces.Where(face => face.Point.y > 0.5f && face.Point.y < 0.8f).ToList();
            Assert.That(faces.Where(face => Mathf.Abs(face.Point.x) < 1.2f && Mathf.Abs(face.Point.z) < 0.7f).Select(face => face.Normal.y), Is.All.GreaterThan(0.5f));
            Assert.That(hanging.Where(face => Mathf.Abs(face.Point.x) < 1f).Select(face => face.Normal.z), Is.Not.Empty.And.All.LessThan(0f), "手前");
            Assert.That(hanging.Where(face => Mathf.Abs(face.Point.z) < 0.7f).Select(face => face.Normal.x), Is.Not.Empty.And.All.GreaterThan(0f), "足元");
        }

        [Test]
        public void 重ねた布は下の布が突き抜けない()
        {
            var lower = MeshOf(Cloth());
            var cover = Cloth();
            (cover.Head, cover.Foot, cover.Front, cover.Top, cover.EndRadius, cover.FrontDrop) = (-0.4f, 0.8f, cover.Front - 0.02f, cover.Top + 0.025f, 0.03f, 0.52f);
            var upper = MeshOf(cover).vertices.Where(p => p.x > -0.3f && p.x < 0.7f).ToList();

            var above = upper.Where(p => Mathf.Abs(p.z) < 0.8f).ToList();
            Assert.That(above, Is.Not.Empty);
            Assert.That(above.Select(p => p.y - HeightAt(lower.vertices, lower.triangles, p)), Is.All.InRange(0f, 0.1f), "上の面");

            Vector3 FromFront(Vector3 p) => new Vector3(p.x, -p.z, p.y);
            var lowerFront = lower.vertices.Select(FromFront).ToList();
            var outside = upper.Where(p => p.z < -0.9f && p.y > 0.56f && p.y < 0.85f).Select(FromFront).ToList();
            Assert.That(outside, Is.Not.Empty);
            Assert.That(outside.Select(p => p.y - HeightAt(lowerFront, lower.triangles, p)), Is.All.InRange(0f, 0.1f), "手前に垂れた面");
        }

        [Test]
        public void 垂れた所でも織り目の大きさが変わらない()
        {
            var made = MeshOf(Cloth());
            var (points, patterns, corners) = (made.vertices, made.uv, made.triangles);
            var ratios = Enumerable.Range(0, corners.Length / 3).Select(i =>
            {
                var (a, b, c) = (corners[i * 3], corners[i * 3 + 1], corners[i * 3 + 2]);
                var (ab, ac) = (patterns[b] - patterns[a], patterns[c] - patterns[a]);
                var drawn = Vector3.Cross(points[b] - points[a], points[c] - points[a]).magnitude;
                return (Drawn: drawn, Ratio: Mathf.Abs(ab.x * ac.y - ab.y * ac.x) / Mathf.Max(drawn, 0.000001f));
            }).ToList();

            var total = ratios.Sum(face => face.Drawn);
            var natural = ratios.Where(face => face.Ratio > 0.7f && face.Ratio < 1.3f).Sum(face => face.Drawn);
            Assert.That(natural / total, Is.GreaterThan(0.9f));
        }

        [Test]
        public void 寝具の布は織り目の凹凸があり平均の色は決めた色と合う()
        {
            var pattern = LookPattern.BedLinen;
            Color[] PixelsOf(string kind)
            {
                var picture = new Texture2D(1, 1);
                created.Add(picture);
                picture.LoadImage(File.ReadAllBytes($"{LookAssets.Root}/Textures/{pattern.Texture}_{kind}.jpg"));
                return picture.GetPixels();
            }

            var colors = PixelsOf("diff");
            var average = colors.Aggregate(Color.clear, (sum, pixel) => sum + pixel) / colors.Length;
            for (var channel = 0; channel < 3; channel++) Assert.That(average[channel], Is.EqualTo(pattern.Average[channel]).Within(0.015f));
            Assert.That(PixelsOf("nor_gl").Average(pixel => Mathf.Abs(pixel.r - 0.5f)), Is.GreaterThan(0.03f), "弱いとのっぺりして見える");
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{LookAssets.Root}/Textures/{pattern.Texture}_nor_gl.jpg");
            Assert.That(importer.maxTextureSize, Is.EqualTo(1024), "縮めると織り目がつぶれる");
            Assert.That(importer.GetPlatformTextureSettings("iOS").maxTextureSize, Is.EqualTo(1024));
        }

        [Test]
        public void カーテンは窓の穴に収まりひだと裾がそろわない()
        {
            foreach (var window in new RoomPlan(SampleRoom.Layout.Room).Windows)
            {
                var draft = new MeshDraft();
                EyeLevelCurtain.AddTo(draft, window, 1f);
                var points = Keep(draft.ToMesh("Curtain")).vertices;
                var start = window.At(window.From, 0f);
                var side = (window.At(window.To, 0f) - start).normalized;
                var inward = -RoomPlan.OutwardOf(window.Side);
                var spots = points.Select(p => (Along: Vector3.Dot(p - start, side), Depth: Vector3.Dot(p - start, inward), p.y)).ToList();

                Assert.That(spots.Select(p => p.Along), Is.All.InRange(-Tolerance, window.To - window.From + Tolerance));
                Assert.That(spots.Select(p => p.y), Is.All.InRange(RoomMeshes.WindowBottom, RoomMeshes.WindowTop));
                Assert.That(spots.Select(p => p.Depth), Is.All.InRange(0.1f, 0.5f), "窓枠か、壁ぎわの家具に刺さる");

                var middle = spots.Where(p => p.y > 1f && p.y < 2f).ToList();
                Assert.That(middle.Max(p => p.Depth) - middle.Min(p => p.Depth), Is.GreaterThan(0.1f), "ひだが浅いと板に見える");
                var hem = spots.Where(p => p.y < 0.3f).GroupBy(p => Mathf.RoundToInt(p.Along * 20f)).Select(near => near.Min(p => p.y)).ToList();
                Assert.That(hem.Max() - hem.Min(), Is.GreaterThan(0.01f), "裾が一直線だと板に見える");
            }
        }

        [Test]
        public void カーテンの表は部屋を向き裏の面が突き抜けない()
        {
            foreach (var window in new RoomPlan(SampleRoom.Layout.Room).Windows)
            {
                var draft = new MeshDraft();
                EyeLevelCurtain.AddTo(draft, window, 1f);
                var made = Keep(draft.ToMesh("Curtain"));
                var inward = -RoomPlan.OutwardOf(window.Side);
                var side = (window.At(1f, 0f) - window.At(0f, 0f)).normalized;

                // 高さを、部屋側への出方に置き換えて比べる
                var points = made.vertices.Select(p => new Vector3(Vector3.Dot(p, side), Vector3.Dot(p, inward), p.y)).ToList();
                var (spots, corners) = (made.vertices, made.triangles);
                var faces = Enumerable.Range(0, corners.Length / 3).Select(i => new[] { corners[i * 3], corners[i * 3 + 1], corners[i * 3 + 2] }).ToList();
                float WayOf(IReadOnlyList<int> face) => Vector3.Dot(Vector3.Cross(spots[face[1]] - spots[face[0]], spots[face[2]] - spots[face[0]]), inward);
                var towardRoom = faces.Where(face => WayOf(face) > 0.0000001f).SelectMany(face => face).ToList();
                var middles = faces.Where(face => WayOf(face) < -0.0000001f).Select(face => (points[face[0]] + points[face[1]] + points[face[2]]) / 3f).ToList();

                Assert.That(middles, Is.Not.Empty);
                Assert.That(middles.Select(p => HeightAt(points, towardRoom, p) - p.y), Is.All.GreaterThan(0f));
            }
        }

        [Test]
        public void カーテンのひだは丸くどれも同じ形にならない()
        {
            const int perFold = 8, middle = 2, low = 4;
            foreach (var window in new RoomPlan(SampleRoom.Layout.Room).Windows)
            {
                var draft = new MeshDraft();
                EyeLevelCurtain.AddTo(draft, window, 1f);
                var points = Keep(draft.ToMesh("Curtain")).vertices;
                var inward = -RoomPlan.OutwardOf(window.Side);
                float DepthOf(Vector3 point) => Vector3.Dot(point, inward);

                // 表の面は、上端から裾まで同じ列数の段で並ぶ。厚みの分の 1 列を除く
                var top = points.Max(p => p.y);
                var columns = points.TakeWhile(p => p.y > top - Tolerance).Count();
                var front = Enumerable.Range(0, columns - 1).ToList();
                Vector3 At(int row, int column) => points[row * columns + column];

                var neighbors = front.Skip(perFold).Select(i => Mathf.Abs(DepthOf(At(middle, i) - At(middle, i - perFold))));
                Assert.That(neighbors.Max(), Is.GreaterThan(0.02f), "隣のひだと同じ形");

                var slopes = front.Skip(1).Select(i => At(middle, i) - At(middle, i - 1)).Select(step => Mathf.Abs(DepthOf(step)) / Mathf.Max(Vector3.ProjectOnPlane(step, inward).magnitude, Tolerance));
                Assert.That(slopes.Max(), Is.GreaterThan(5f), "ひだの先が細いと、とがって見える");

                var shifts = front.Select(i => Vector3.ProjectOnPlane(At(middle, i) - At(low, i), Vector3.up).magnitude);
                Assert.That(shifts.Max(), Is.GreaterThan(0.01f), "上から下まで同じ形");

                var pairs = front.Select(i => Mathf.Abs(DepthOf(At(middle, i) - points[points.Length / 2 + middle * columns + i])));
                Assert.That(pairs.Max(), Is.GreaterThan(0.005f), "左右が同じ形");
            }
        }

        private static DrapedCloth Cloth() => new DrapedCloth
        {
            Head = -1.5f, Foot = 1.5f, Front = -1f, Back = 1f, Top = 1f, FrontDrop = 0.6f, FootDrop = 0.6f, Puff = 0.05f, Wrinkle = 0.1f, Fold = 0.05f,
        };

        /// <summary>手前に垂れた裾の、場所ごとの高さ。</summary>
        private static List<float> BottomsAlong(Mesh mesh)
        {
            return mesh.vertices.Where(p => p.z < -0.9f && Mathf.Abs(p.x) < 1.2f).GroupBy(p => Mathf.RoundToInt(p.x * 5f)).Select(near => near.Min(p => p.y)).ToList();
        }

        /// <summary>真上から見て同じ位置の、布の上の面の高さ。</summary>
        private static float HeightAt(IReadOnlyList<Vector3> points, IReadOnlyList<int> corners, Vector3 spot)
        {
            var (x, z) = (spot.x, spot.z);
            var highest = float.NegativeInfinity;
            for (var i = 0; i < corners.Count; i += 3)
            {
                var (a, b, c) = (points[corners[i]], points[corners[i + 1]], points[corners[i + 2]]);
                var area = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z);
                if (Mathf.Abs(area) < 0.0000001f) continue;

                var v = ((x - a.x) * (c.z - a.z) - (c.x - a.x) * (z - a.z)) / area;
                var w = ((b.x - a.x) * (z - a.z) - (x - a.x) * (b.z - a.z)) / area;
                if (v < 0f || w < 0f || v + w > 1f) continue;

                highest = Mathf.Max(highest, a.y + v * (b.y - a.y) + w * (c.y - a.y));
            }

            return highest;
        }

        private Mesh MeshOf(DrapedCloth cloth)
        {
            var draft = new MeshDraft();
            cloth.AddTo(draft, 0, 1f);
            return Keep(draft.ToMesh("Cloth"));
        }

        private Mesh Keep(Mesh mesh)
        {
            created.Add(mesh);
            return mesh;
        }
    }
}
