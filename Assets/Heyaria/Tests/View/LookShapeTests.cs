using System.Collections.Generic;
using System.IO;
using System.Linq;
using Heyaria.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Heyaria.View.Tests
{
    /// <summary>家具の形を作る部品。</summary>
    public class LookShapeTests
    {
        private const float Tolerance = 0.001f;

        // 葉の根元と先は三角形がつぶれていて、計算の誤差で裏返る
        private const float DegenerateArea = 0.000001f;
        private readonly List<Mesh> created = new List<Mesh>();

        [TearDown]
        public void TearDown()
        {
            foreach (var mesh in created) Object.DestroyImmediate(mesh);
            created.Clear();
        }

        [Test]
        public void 既製の形は決めた大きさになり床に立って正面が手前を向く()
        {
            // 低い側（z が大きい側）を正面とみなす
            var made = Shrink(Slope(), new Vector3(4f, 1f, 2f));

            Assert.That(Vector3.Distance(made.bounds.size, new Vector3(4f, 1f, 2f)), Is.LessThan(Tolerance));
            Assert.That(Vector3.Distance(made.bounds.center, new Vector3(0f, 0.5f, 0f)), Is.LessThan(Tolerance));
            Assert.That(made.vertices.Where(p => p.y < Tolerance).Select(p => p.z), Is.All.EqualTo(-1f).Within(Tolerance));
        }

        [Test]
        public void 既製の形は縦横の縮め方が違っても面の向きと模様が合う()
        {
            var original = Slope();
            var made = Shrink(original, new Vector3(4f, 1f, 2f));

            var (points, corners) = (made.vertices, made.triangles);
            var face = Vector3.Cross(points[corners[1]] - points[corners[0]], points[corners[2]] - points[corners[0]]).normalized;
            Assert.That(made.normals.Select(normal => Vector3.Distance(normal, face)), Is.All.LessThan(Tolerance));
            Assert.That(made.uv, Is.EqualTo(original.uv));
        }

        [Test]
        public void 既製の形に無い部分の名前はエラーになる()
        {
            Assert.That(() => LookAssets.LoadModel("sofa_03", "piano"), Throws.TypeOf<FileNotFoundException>().With.Message.Contains("piano"));
        }

        [Test]
        public void 環境光の画像が無いとエラーになる() => Assert.That(() => LookAssets.LoadSky("nowhere"), Throws.TypeOf<FileNotFoundException>());

        [Test]
        public void 回した形は決めた足元に立つ()
        {
            var draft = new MeshDraft();
            LatheShape.AddTo(draft, 0, 1f, new Vector3(2f, 0f, 3f), new[] { new Vector2(0.5f, 0f), new Vector2(0.5f, 1f) });

            Assert.That(Vector3.Distance(Keep(draft.ToMesh("Post")).bounds.center, new Vector3(2f, 0.5f, 3f)), Is.LessThan(Tolerance));
        }

        [Test]
        public void しわを付けても面がつながり決めた高さより大きくずれない()
        {
            const float wrinkle = 0.05f;
            var size = new Vector3(2f, 0.6f, 1.4f);
            var draft = new MeshDraft();
            new RoundedBox(Vector3.up, size, 0.1f, wrinkle: wrinkle).AddTo(draft, 0, 1f);
            var made = Keep(draft.ToMesh("Cloth"));

            Assert.That(OpenEdgesOf(made), Is.Zero);
            for (var axis = 0; axis < 3; axis++) Assert.That(made.bounds.size[axis], Is.EqualTo(size[axis]).Within(wrinkle * 2f));
            Assert.That(made.normals.Select(normal => normal.magnitude), Is.All.EqualTo(1f).Within(Tolerance));
            var top = made.vertices.Where(p => p.y > 1.2f && Mathf.Abs(p.x) < 0.8f && Mathf.Abs(p.z) < 0.5f).Select(p => p.y).ToList();
            Assert.That(top.Max() - top.Min(), Is.GreaterThan(wrinkle / 5f));
        }

        [Test]
        public void 幅の広い葉は表と裏があり模様が1枚に1つ収まる()
        {
            var draft = new MeshDraft();
            new BroadLeafShape(Vector3.up, 90f, 0.5f, 0.2f, 0.3f).AddTo(draft, 0);
            var made = Keep(draft.ToMesh("Leaf"));

            Assert.That(made.bounds.max.x, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(made.bounds.size.z, Is.InRange(0.27f, 0.3f + Tolerance));
            Assert.That(made.uv.SelectMany(uv => new[] { uv.x, uv.y }), Is.All.InRange(0f, 1f));
            Assert.That(made.normals.Count(normal => normal.y > 0f), Is.EqualTo(made.vertexCount / 2));
            Assert.That(FacesAgainstNormals(made), Is.Zero);
        }

        [Test]
        public void カーテンは保存しても布を通る光が残る()
        {
            var style = LookStyle.All()[0];

            Assert.That(LookAssets.Load(style, style.EyeLevel.Curtain).IsKeywordEnabled("_EMISSION"), Is.True);
        }

        [Test]
        public void 窓の外の絵が無いとエラーになる()
        {
            Assert.That(() => LookAssets.SavePicture(LookStyle.All()[0], "Nowhere", "nowhere", Color.white), Throws.TypeOf<FileNotFoundException>());
        }

        /// <summary>z が増えるほど低くなる坂。</summary>
        private Mesh Slope()
        {
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(0f, 3f, 0f), new Vector3(0f, 1f, 5f), new Vector3(1f, 1f, 5f), new Vector3(1f, 3f, 0f) },
                uv = new[] { new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Keep(mesh);
        }

        /// <summary>面の表が、法線と逆を向いている三角形の数。逆だと、その側から見えない。</summary>
        private static int FacesAgainstNormals(Mesh mesh)
        {
            var (points, normals, corners) = (mesh.vertices, mesh.normals, mesh.triangles);
            return Enumerable.Range(0, corners.Length / 3).Count(i =>
            {
                var (a, b, c) = (corners[i * 3], corners[i * 3 + 1], corners[i * 3 + 2]);
                return Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), normals[a] + normals[b] + normals[c]) < -DegenerateArea;
            });
        }

        /// <summary>片側にしか面が無い辺の数。0 なら穴が無い。</summary>
        private static int OpenEdgesOf(Mesh mesh)
        {
            var points = mesh.vertices.Select(point => Vector3Int.RoundToInt(point * 10000f)).ToArray();
            var corners = mesh.triangles;
            var edges = new HashSet<(Vector3Int, Vector3Int)>();
            for (var i = 0; i < corners.Length; i++)
            {
                var next = i % 3 == 2 ? i - 2 : i + 1;
                edges.Add((points[corners[i]], points[corners[next]]));
            }

            return edges.Count(edge => !edges.Contains((edge.Item2, edge.Item1)));
        }

        private Mesh Shrink(Mesh original, Vector3 size)
        {
            var draft = new MeshDraft();
            new ReadyMadeShape(new[] { original }, size).AddTo(draft);
            return Keep(draft.ToMesh("Made"));
        }

        private Mesh Keep(Mesh mesh)
        {
            created.Add(mesh);
            return mesh;
        }
    }
}
