using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Heyaria.View.Tests
{
    public class FurnitureLookTests
    {
        private const string CatalogPath = "Assets/Heyaria/Look/Furniture/FurnitureModels.asset";
        private const string CubePath = "Cube.fbx";
        private const float Tolerance = 0.001f;
        private const int MaxTriangles = 10000;

        private readonly List<Object> created = new List<Object>();
        private FurnitureModelCatalog models;

        private static IEnumerable<Furniture> Kinds => SampleRoom.Layout.Placements.Select(item => item.Furniture).GroupBy(kind => kind.Id).Select(group => group.First());

        [SetUp]
        public void SetUp() => models = AssetDatabase.LoadAssetAtPath<FurnitureModelCatalog>(CatalogPath);

        [TearDown]
        public void TearDown()
        {
            foreach (var item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        [TestCase("bed")]
        [TestCase("sofa")]
        [TestCase("table")]
        [TestCase("fridge")]
        public void 家具の種類のIDから見た目を引ける(string id)
        {
            var model = models.Find(id);

            Assert.That(model, Is.Not.Null);
            Assert.That(model.Materials, Is.Not.Empty.And.All.Not.Null);
        }

        [Test]
        public void 一覧に無い家具の見た目はnull() => Assert.That(models.Find("piano"), Is.Null);

        [TestCaseSource(nameof(Kinds))]
        public void 見た目はマス目と高さに収まり床に立つ(Furniture kind)
        {
            var bounds = MeshOf(kind.Id).bounds;

            Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(-kind.Width / 2f - Tolerance));
            Assert.That(bounds.max.x, Is.LessThanOrEqualTo(kind.Width / 2f + Tolerance));
            Assert.That(bounds.min.z, Is.GreaterThanOrEqualTo(-kind.Depth / 2f - Tolerance));
            Assert.That(bounds.max.z, Is.LessThanOrEqualTo(kind.Depth / 2f + Tolerance));
            Assert.That(bounds.min.y, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(bounds.max.y, Is.LessThanOrEqualTo(FurnitureShape.HeightOf(kind) + Tolerance));
        }

        [TestCaseSource(nameof(Kinds))]
        public void 見た目はマス目をほぼ埋める(Furniture kind)
        {
            var size = MeshOf(kind.Id).bounds.size;

            Assert.That(size.x, Is.GreaterThan(kind.Width - 0.25f));
            Assert.That(size.z, Is.GreaterThan(kind.Depth - 0.25f));
        }

        [TestCaseSource(nameof(Kinds))]
        public void 前後の形が違い正面が分かる(Furniture kind)
        {
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 100f);
            var positions = MeshOf(kind.Id).vertices;
            var keys = new HashSet<Vector3Int>(positions.Select(Key));

            Assert.That(positions.Count(p => !keys.Contains(Key(new Vector3(p.x, p.y, -p.z)))), Is.GreaterThan(positions.Length / 20));
        }

        [TestCaseSource(nameof(Kinds))]
        public void ポリゴン数が上限に収まる(Furniture kind)
        {
            Assert.That(MeshOf(kind.Id).triangles.Length / 3, Is.LessThan(MaxTriangles));
        }

        [Test]
        public void 置けないときは全体が赤くなり戻せる()
        {
            var body = Build(models, Kinds.First(kind => kind.Id == "sofa"), out var root);
            var renderer = root.GetComponentInChildren<FurnitureModel>().Body;
            var before = renderer.sharedMaterials;

            body.ShowProblem(true);

            Assert.That(renderer.sharedMaterials, Has.Length.EqualTo(before.Length));
            Assert.That(HexOf(renderer.sharedMaterials), Is.All.EqualTo(ColorUtility.ToHtmlStringRGB(BlockColors.Problem)));
            Assert.That(HexOf(before), Has.None.EqualTo(ColorUtility.ToHtmlStringRGB(BlockColors.Problem)));

            body.ShowProblem(false);

            Assert.That(renderer.sharedMaterials, Is.EqualTo(before));
        }

        [Test]
        public void 見た目の無い家具は箱で表示する()
        {
            Build(null, Kinds.First(), out var root);

            Assert.That(root.GetComponentInChildren<FurnitureModel>(), Is.Null);
            Assert.That(root.Find("Body"), Is.Not.Null);
            Assert.That(root.Find("Front"), Is.Not.Null);
        }

        [Test]
        public void 持ち上げても影は床に残る()
        {
            var body = Build(models, Kinds.First(), out var root);
            var shadow = root.Find("Shadow");
            body.KeepShadowOnFloor(0f);
            var onFloor = shadow.position.y;

            root.position = Vector3.up * 0.35f;
            body.KeepShadowOnFloor(0.35f);

            Assert.That(shadow.position.y, Is.EqualTo(onFloor).Within(Tolerance));
        }

        private static IEnumerable<string> HexOf(IEnumerable<Material> materials) => materials.Select(material => ColorUtility.ToHtmlStringRGB(material.color));

        private Mesh MeshOf(string id) => models.Find(id).GetComponent<MeshFilter>().sharedMesh;

        private FurnitureBody Build(FurnitureModelCatalog catalog, Furniture kind, out Transform root)
        {
            var cube = Resources.GetBuiltinResource<Mesh>(CubePath);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var shadow = new Material(Shader.Find("Heyaria/Contact Shadow"));
            var parent = new GameObject("Furniture");
            created.AddRange(new Object[] { parent, material, shadow });
            root = parent.transform;
            return new FurnitureBuilder(catalog, new BlockFactory(cube, material), cube, shadow).Build(kind, Color.gray, root);
        }
    }
}
