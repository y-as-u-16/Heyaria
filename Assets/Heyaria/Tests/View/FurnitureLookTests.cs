using System.Collections.Generic;
using System.Linq;
using Heyaria.Editor;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Heyaria.View.Tests
{
    [TestFixture("nordic", true)]
    [TestFixture("hotel", true)]
    [TestFixture("classic", false)]
    public class FurnitureLookTests
    {
        private const string CubePath = "Cube.fbx";
        private const float Tolerance = 0.001f;
        private const int MaxTriangles = 10000;

        // ベッドのヘッドボードは手前から奥まであるので、前後を比べるときは除く
        private const float HeadboardEdge = -2f;

        private readonly LookStyle style;
        private readonly bool hasBedBackPanel;
        private readonly List<Object> created = new List<Object>();
        private FurnitureModelCatalog models;

        /// <param name="styleId">雰囲気の ID。</param>
        /// <param name="hasBedBackPanel">ベッドの長い辺の片側にも板があるか。無いベッドは前後が同じ形になる。</param>
        public FurnitureLookTests(string styleId, bool hasBedBackPanel)
        {
            style = LookStyle.All().Single(item => item.Id == styleId);
            this.hasBedBackPanel = hasBedBackPanel;
        }

        private static IEnumerable<Furniture> Kinds => SampleRoom.Catalog.Furniture;

        [SetUp]
        public void SetUp() => models = LoadModels();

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
        [TestCase("rug")]
        [TestCase("plant")]
        [TestCase("lamp")]
        [TestCase("cushion")]
        [TestCase("desk")]
        [TestCase("chair")]
        [TestCase("shelf")]
        [TestCase("washer")]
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

        [Test]
        public void ソファの背もたれは奥にある() => Assert.That(RiseTowardBack(MeshOf("sofa"), 0), Is.GreaterThan(0.2f));

        [Test]
        public void いすの背もたれは奥にある()
        {
            var vertices = MeshOf("chair").vertices;

            Assert.That(vertices.Where(p => p.z > 0.2f).Max(p => p.y), Is.GreaterThan(vertices.Where(p => p.z < -0.2f).Max(p => p.y) + 0.3f));
        }

        // 脚や縁も金属の机があるので、前後のつり合いで見る
        [Test]
        public void 机の取っ手は手前にある()
        {
            var mesh = MeshOf("desk");
            var vertices = mesh.vertices;

            Assert.That(mesh.GetIndices(1).Average(index => vertices[index].z), Is.LessThan(-0.05f));
        }

        [Test]
        public void ベッドの背板は奥にある()
        {
            Assert.That(RiseTowardBack(MeshOf("bed"), 2), hasBedBackPanel ? Is.GreaterThan(0.2f) : Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void ベッドの頭側は左にある()
        {
            var mesh = MeshOf("bed");
            var vertices = mesh.vertices;
            var wood = mesh.GetIndices(2).Select(index => vertices[index]).ToList();

            Assert.That(wood.Where(p => p.x < HeadboardEdge).Max(p => p.y), Is.GreaterThan(wood.Where(p => p.x > -HeadboardEdge).Max(p => p.y) + 0.2f));
        }

        [TestCase("table")]
        [TestCase("fridge")]
        public void 取っ手は手前にある(string id) => Assert.That(IsHandleInFront(MeshOf(id)), Is.True);

        [Test]
        public void 洗濯機の扉は手前にある()
        {
            var mesh = MeshOf("washer");
            var vertices = mesh.vertices;

            Assert.That(mesh.GetIndices(2).Max(index => vertices[index].z), Is.LessThan(-0.7f));
        }

        [Test]
        public void 一覧の家具はすべて家具のデータにある()
        {
            Assert.That(models.FurnitureIds, Is.SubsetOf(SampleRoom.Catalog.Furniture.Select(kind => kind.Id)));
        }

        [TestCaseSource(nameof(Kinds))]
        public void 画面に出した家具もマス目に収まる(Furniture kind)
        {
            foreach (var rotation in new[] { Rotation.Deg0, Rotation.Deg90 })
            {
                var item = ViewTestRooms.Place("item", kind, 2, 1, rotation);
                CreateView(item, out var root);
                var drawn = root.GetComponentInChildren<FurnitureModel>().Body.bounds;
                var cells = BoardSpace.BoundsOf(item.Footprint, FurnitureShape.HeightOf(kind));

                Assert.That(drawn.min.x, Is.InRange(cells.min.x - Tolerance, cells.min.x + 0.15f));
                Assert.That(drawn.max.x, Is.InRange(cells.max.x - 0.15f, cells.max.x + Tolerance));
                Assert.That(drawn.min.z, Is.InRange(cells.min.z - Tolerance, cells.min.z + 0.15f));
                Assert.That(drawn.max.z, Is.InRange(cells.max.z - 0.15f, cells.max.z + Tolerance));
                Assert.That(drawn.max.y, Is.InRange(cells.max.y * 0.9f, cells.max.y + Tolerance));
            }
        }

        [Test]
        public void 家具の表示が赤と持ち上げに従う()
        {
            var item = ViewTestRooms.Place("sofa-1", Kinds.First(kind => kind.Id == "sofa"), 2, 1);
            var view = CreateView(item, out var root);
            var body = root.GetComponentInChildren<FurnitureModel>().Body;
            var shadow = root.GetComponentsInChildren<Transform>().First(part => part.name == "Shadow");

            view.ShowProblem(true);
            for (var i = 0; i < 120; i++) view.Follow(item, 0f, true, 1f / 60f);

            Assert.That(HexOf(body.sharedMaterials), Is.All.EqualTo(ColorUtility.ToHtmlStringRGB(BlockColors.Problem)));
            Assert.That(body.bounds.min.y, Is.GreaterThan(0.3f));
            Assert.That(shadow.position.y, Is.InRange(0f, 0.08f));
        }

        [Test]
        public void 作り直し忘れが無い()
        {
            foreach (var recipe in style.Furniture)
            {
                var made = recipe.ToMesh();
                created.Add(made);
                var saved = MeshOf(recipe.FurnitureId);
                var savedPoints = saved.vertices;
                var model = models.Find(recipe.FurnitureId);

                Assert.That(saved.vertexCount, Is.EqualTo(made.vertexCount), recipe.FurnitureId);
                Assert.That(made.vertices.Where((point, i) => Vector3.Distance(point, savedPoints[i]) > Tolerance), Is.Empty, recipe.FurnitureId);
                Assert.That(made.normals.Zip(saved.normals, Vector3.Distance), Is.All.LessThan(Tolerance), recipe.FurnitureId);
                Assert.That(made.uv.Zip(saved.uv, Vector2.Distance), Is.All.LessThan(Tolerance), recipe.FurnitureId);
                Assert.That(Enumerable.Range(0, made.subMeshCount).All(slot => made.GetIndices(slot).SequenceEqual(saved.GetIndices(slot))), Is.True, recipe.FurnitureId);
                Assert.That(model.Materials.Select(material => material.name), Is.EqualTo(recipe.Materials.Select(material => material.Name)), recipe.FurnitureId);
                Assert.That(model.ShadowStrength, Is.EqualTo(recipe.ShadowStrength), recipe.FurnitureId);
            }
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
            Assert.That(root.Find("Body").GetComponent<Renderer>().renderingLayerMask, Is.EqualTo(uint.MaxValue), "家具の光が当たらない");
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

        [TestCaseSource(nameof(Kinds))]
        public void 色を変えると先頭の部分だけが選んだ色の平均になる(Furniture kind)
        {
            var body = Build(models, kind, out var root);
            var model = root.GetComponentInChildren<FurnitureModel>();
            var before = model.Body.sharedMaterials;

            foreach (var color in kind.Colors)
            {
                body.Paint(color.ToUnity());

                var after = model.Body.sharedMaterials;
                Assert.That(after.Skip(1), Is.EqualTo(before.Skip(1)));
                Assert.That(after[0].mainTexture, Is.EqualTo(before[0].mainTexture));
                var shown = (after[0].color.linear * model.PatternAverage.linear).gamma;
                Assert.That(ColorUtility.ToHtmlStringRGB(shown), Is.EqualTo(ColorUtility.ToHtmlStringRGB(color.ToUnity())), color.Name);
            }
        }

        [Test]
        public void 赤い間に色を変えても赤のままで戻すと新しい色になる()
        {
            var body = Build(models, Kinds.First(kind => kind.Id == "fridge"), out var root);
            var renderer = root.GetComponentInChildren<FurnitureModel>().Body;

            body.ShowProblem(true);
            body.Paint(Color.black);
            Assert.That(HexOf(renderer.sharedMaterials), Is.All.EqualTo(ColorUtility.ToHtmlStringRGB(BlockColors.Problem)));

            body.ShowProblem(false);
            Assert.That(renderer.sharedMaterial.color, Is.EqualTo(Color.black));
        }

        [Test]
        public void 同じ色の家具どうしはマテリアルを共有する()
        {
            var sofa = Kinds.First(kind => kind.Id == "sofa");
            var builder = CreateBuilder(models);
            var roots = new[] { CreateRoot(), CreateRoot() };
            foreach (var root in roots) builder.Build(sofa, Color.gray, root).Paint(Color.black);

            var materials = roots.Select(root => root.GetComponentInChildren<FurnitureModel>().Body.sharedMaterial).ToList();
            Assert.That(materials[0], Is.SameAs(materials[1]));
        }

        [Test]
        public void ラグの上の家具の影はラグに隠れない()
        {
            var rugKind = Kinds.First(kind => kind.IsFlat);
            Build(models, rugKind, out var rug);
            Build(models, Kinds.First(kind => kind.Id == "sofa"), out var sofa);
            var rugTop = rug.GetComponentInChildren<FurnitureModel>().Body.bounds.max.y;

            Assert.That(sofa.Find("Shadow").position.y, Is.GreaterThan(rugTop + 0.005f));
            Assert.That(rug.Find("Shadow").position.y, Is.LessThan(rugTop));
        }

        [Test]
        public void 選ぶと足元の色が変わりやめると戻る()
        {
            var body = Build(models, Kinds.First(), out var root);
            var shadow = root.Find("Shadow").GetComponent<Renderer>();
            var before = ShadowColorOf(shadow);

            body.ShowSelected(true);
            Assert.That(ShadowColorOf(shadow), Is.Not.EqualTo(before));

            body.ShowSelected(false);
            Assert.That(ShadowColorOf(shadow), Is.EqualTo(before));
        }

        private static Color ShadowColorOf(Renderer shadow)
        {
            var properties = new MaterialPropertyBlock();
            shadow.GetPropertyBlock(properties);
            return properties.GetColor("_Color");
        }

        private static IEnumerable<string> HexOf(IEnumerable<Material> materials) => materials.Select(material => ColorUtility.ToHtmlStringRGB(material.color));

        private Mesh MeshOf(string id) => models.Find(id).GetComponent<MeshFilter>().sharedMesh;

        private FurnitureModelCatalog LoadModels() => AssetDatabase.LoadAssetAtPath<FurnitureModelCatalog>($"{style.Folder}/Furniture/FurnitureModels.asset");

        /// <summary>奥のいちばん高い所が、手前よりどれだけ高いか。</summary>
        private static float RiseTowardBack(Mesh mesh, int slot) => HighestAt(mesh, slot, back: true) - HighestAt(mesh, slot, back: false);

        private static float HighestAt(Mesh mesh, int slot, bool back)
        {
            var edge = mesh.bounds.extents.z * 0.6f;
            var vertices = mesh.vertices;
            return mesh.GetIndices(slot).Select(index => vertices[index]).Where(p => back ? p.z > edge : p.z < -edge).Where(p => p.x > HeadboardEdge).Max(p => p.y);
        }

        /// <summary>取っ手は 2 番目のマテリアルで、扉の飾りよりはっきり手前に出ている。</summary>
        private static bool IsHandleInFront(Mesh mesh)
        {
            const float leastReach = 0.04f;
            var vertices = mesh.vertices;
            float FrontOf(int slot) => mesh.GetIndices(slot).Select(index => vertices[index]).Where(p => p.y < 1.25f).Min(p => p.z);
            return FrontOf(1) < FrontOf(0) - leastReach;
        }

        private FurnitureBody Build(FurnitureModelCatalog catalog, Furniture kind, out Transform root)
        {
            root = CreateRoot();
            return CreateBuilder(catalog).Build(kind, Color.gray, root);
        }

        private FurnitureView CreateView(PlacedFurniture item, out Transform root)
        {
            root = CreateRoot();
            return new FurnitureView(item, Color.gray, 0f, CreateBuilder(models), root);
        }

        private Transform CreateRoot()
        {
            var root = new GameObject("Furniture");
            created.Add(root);
            return root.transform;
        }

        private FurnitureBuilder CreateBuilder(FurnitureModelCatalog catalog)
        {
            var cube = Resources.GetBuiltinResource<Mesh>(CubePath);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var shadow = new Material(Shader.Find("Heyaria/Contact Shadow"));
            created.AddRange(new Object[] { material, shadow });
            return new FurnitureBuilder(catalog, new BlockFactory(cube, material), cube, shadow);
        }
    }
}
