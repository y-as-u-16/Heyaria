using System.Collections.Generic;
using System.Linq;
using Heyaria.Editor;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Heyaria.View.Tests
{
    /// <summary>人の目線の部屋の、部品の形。</summary>
    public class EyeLevelPartsTests
    {
        private const float Tolerance = 0.001f;

        // 家具の胴は、マス目より片側 0.07 だけ小さい
        private const float FurnitureGap = 0.07f;

        private static IEnumerable<string> StyleIds => LookStyle.All().Select(style => style.Id);

        private readonly List<Mesh> created = new List<Mesh>();
        private RoomPlan plan;
        private IReadOnlyDictionary<string, MeshDraft> parts;

        [SetUp]
        public void SetUp()
        {
            plan = new RoomPlan(SampleRoom.Layout.Room);
            parts = EyeLevelParts.All(plan, LookStyle.All()[0].EyeLevel);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var mesh in created) Object.DestroyImmediate(mesh);
            created.Clear();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [TestCaseSource(nameof(StyleIds))]
        public void どの雰囲気でも同じ形を使え作り直し忘れが無い(string styleId)
        {
            parts = EyeLevelParts.All(plan, LookStyle.All().Single(style => style.Id == styleId).EyeLevel);
            var room = EditorSceneManager.OpenScene("Assets/Scenes/Room.unity", OpenSceneMode.Single).GetRootGameObjects().Single(root => root.name == "Eye Level Room");

            foreach (var name in parts.Keys)
            {
                var made = CornersOf(MeshOf(name));
                var saved = CornersOf(room.transform.Find(name).GetComponent<MeshFilter>().sharedMesh);

                Assert.That(saved.Count, Is.EqualTo(made.Count), name);
                Assert.That(made.Zip(saved, (a, b) => Vector3.Distance(a.Point, b.Point) + Vector3.Distance(a.Normal, b.Normal) + Vector2.Distance(a.Pattern, b.Pattern)), Is.All.LessThan(Tolerance), name);
            }
        }

        [Test]
        public void 壁ぎわの家具の胴に刺さらない([Values(EyeLevelParts.Baseboards, EyeLevelParts.Trims, EyeLevelParts.Curtains, EyeLevelParts.WindowFrames)] string name, [Values] bool isSecondRoom)
        {
            if (isSecondRoom) plan = new RoomPlan(SampleRoom.LayoutB.Room);
            parts = EyeLevelParts.All(plan, LookStyle.All()[0].EyeLevel);

            Assert.That(MeshOf(name).vertices.Where(ReachesFurniture), Is.Empty);
        }

        /// <summary>壁から家具までのすき間を越えて、床の上に出ているか。</summary>
        private bool ReachesFurniture(Vector3 point)
        {
            var sides = new[] { -FurnitureGap, FurnitureGap };
            return sides.SelectMany(x => sides.Select(y => (x, y))).All(side =>
            {
                var kind = plan.KindAt(point.x + side.x, -point.z + side.y);
                return kind == CellKind.Floor || kind == CellKind.Beam;
            });
        }

        /// <summary>光の焼き込みの準備で頂点が分かれることがあるので、三角形の角の順に並べて比べる。</summary>
        private static List<(Vector3 Point, Vector3 Normal, Vector2 Pattern)> CornersOf(Mesh mesh)
        {
            var (points, normals, patterns) = (mesh.vertices, mesh.normals, mesh.uv);
            return mesh.triangles.Select(corner => (points[corner], normals[corner], patterns[corner])).ToList();
        }

        private Mesh MeshOf(string name)
        {
            var mesh = parts[name].ToMesh(name);
            created.Add(mesh);
            return mesh;
        }
    }
}
