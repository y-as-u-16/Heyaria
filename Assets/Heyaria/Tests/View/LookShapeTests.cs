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
