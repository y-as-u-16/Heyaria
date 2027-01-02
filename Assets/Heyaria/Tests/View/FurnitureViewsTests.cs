using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEngine;
using static Heyaria.View.Tests.ViewTestRooms;

namespace Heyaria.View.Tests
{
    /// <summary>配置が変わったとき、画面に出ている物が増えたり消えたりするか。</summary>
    public class FurnitureViewsTests
    {
        private const float Frame = 1f / 60f;

        private static readonly Furniture Plant = new Furniture("plant", "植物", 1, 1, limit: 3, colors: new[] { new FurnitureColor("white", "ホワイト", "#FFFFFF"), new FurnitureColor("black", "ブラック", "#000000") });

        private Transform root;
        private Material material;
        private FurnitureBuilder builder;
        private RoomController controller;
        private FurnitureViews views;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Room").transform;
            material = new Material(Shader.Find("Heyaria/Contact Shadow"));
            controller = new RoomController(Layout(Place("a", Box, 2, 2)), Portrait);
            builder = CreateBuilder("Cube.fbx");
            views = new FurnitureViews(controller.Layout, builder, root);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root.gameObject);
            Object.DestroyImmediate(material);
        }

        [Test]
        public void 足した小物は上から降りてきて床に着く()
        {
            controller.AddAccessory(Plant, Plant.Limit);
            views.Follow(controller, Frame);

            var plant = root.Find("plant-1");
            Assert.That(plant, Is.Not.Null);
            Assert.That(plant.position.y, Is.GreaterThan(1f));
            for (var i = 0; i < 120; i++) views.Follow(controller, Frame);
            Assert.That(plant.position.y, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void 足した小物はしばらく足元が光り自分で消える()
        {
            controller.AddAccessory(Plant, Plant.Limit);
            for (var i = 0; i < 60; i++) views.Follow(controller, Frame);
            Assert.That(GlowOf("plant-1"), Is.GreaterThan(0.9f), "1 秒たっても、どれを足したか分かる");

            for (var i = 0; i < 60; i++) views.Follow(controller, Frame);
            Assert.That(GlowOf("plant-1"), Is.LessThan(0.9f));
        }

        [Test]
        public void 足した小物を選んでいる間は光り続ける()
        {
            controller.AddAccessory(Plant, Plant.Limit);
            controller.Select("plant-1");

            for (var i = 0; i < 180; i++) views.Follow(controller, Frame);

            Assert.That(GlowOf("plant-1"), Is.GreaterThan(0.9f));
        }

        [Test]
        public void 重なった家具は上に浮き離すと床に戻る()
        {
            controller = new RoomController(Layout(Place("a", Sofa, 2, 2), Place("b", Box, 3, 2)), Portrait);
            for (var i = 0; i < 120; i++) views.Follow(controller, Frame);
            Assert.That(root.Find("a").position.y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(root.Find("b").position.y, Is.EqualTo(FurnitureShape.HeightOf(Sofa)).Within(0.01f));

            controller = new RoomController(controller.Layout.Move("b", new GridPoint(3, 4)), Portrait);
            for (var i = 0; i < 120; i++) views.Follow(controller, Frame);
            Assert.That(root.Find("b").position.y, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void 選んだ小物をしまうと消えて同じ名前でまた足せる()
        {
            controller.AddAccessory(Plant, Plant.Limit);
            controller.Select("plant-1");
            views.Follow(controller, Frame);

            controller.PutAwaySelected();
            views.Follow(controller, Frame);
            Assert.That(Names(), Is.EqualTo(new[] { "a" }));

            controller.AddAccessory(Plant, Plant.Limit);
            views.Follow(controller, Frame);
            Assert.That(Names(), Is.EqualTo(new[] { "a", "plant-1" }));
        }

        [Test]
        public void 色を変えると画面の小物の色も変わる()
        {
            controller.AddAccessory(Plant, Plant.Limit);
            controller.Select("plant-1");
            views.Follow(controller, Frame);
            Assert.That(ColorOf("plant-1"), Is.EqualTo(Color.white));

            controller.PaintSelected("black");
            views.Follow(controller, Frame);
            Assert.That(ColorOf("plant-1"), Is.EqualTo(Color.black));
        }

        [Test]
        public void 画像に写すときは選択の印と赤が消え次のフレームで戻る()
        {
            controller = new RoomController(Layout(Place("a", Box, 2, 2), Place("b", Box, 2, 2)), Portrait);
            controller.Select("a");
            views.Follow(controller, Frame);
            Assert.That(GlowOf("a"), Is.GreaterThan(0.9f));
            var red = ColorOf("a");

            views.Pose(controller.Layout);
            Assert.That(GlowOf("a"), Is.LessThan(0.9f));
            Assert.That(ColorOf("a"), Is.Not.EqualTo(red));
            Assert.That(root.Find("b").position.y, Is.Zero, "つかむために浮かせた分は、写さない");

            views.Follow(controller, Frame);
            Assert.That(GlowOf("a"), Is.GreaterThan(0.9f));
            Assert.That(ColorOf("a"), Is.EqualTo(red));
        }

        [Test]
        public void 画像に写すときは降りてくる途中の小物も床に置く()
        {
            controller.AddAccessory(Plant, Plant.Limit);
            views.Follow(controller, Frame);

            views.Pose(controller.Layout);

            Assert.That(root.Find("plant-1").position.y, Is.EqualTo(0f).Within(0.001f));
            Assert.That(GlowOf("plant-1"), Is.LessThan(0.9f), "足した合図の光は写さない");
        }

        [Test]
        public void 見た目を作り直しても位置と色と選択と赤が残る()
        {
            controller = new RoomController(Layout(Place("a", Box, 2, 2), Place("b", Box, 2, 2, Rotation.Deg90)), Portrait);
            controller.AddAccessory(Plant, Plant.Limit);
            controller.Select("plant-1");
            controller.PaintSelected("black");
            controller.Select("a");
            for (var i = 0; i < 120; i++) views.Follow(controller, Frame);
            var before = Names().Select(name => (name, root.Find(name).position, root.Find(name).rotation, ColorOf(name))).ToArray();

            views.Rebuild(CreateBuilder("Sphere.fbx"));
            builder.Dispose();
            views.Follow(controller, Frame);

            var after = Names().Select(name => (name, root.Find(name).position, root.Find(name).rotation, ColorOf(name))).ToArray();
            Assert.That(after.Select(item => item.name), Is.EqualTo(before.Select(item => item.name)));
            for (var i = 0; i < after.Length; i++)
            {
                Assert.That(Vector3.Distance(after[i].position, before[i].position), Is.LessThan(0.01f), "降りてくる動きを見せない");
                Assert.That(Quaternion.Angle(after[i].rotation, before[i].rotation), Is.LessThan(0.1f), after[i].name);
                Assert.That(after[i].Item4, Is.EqualTo(before[i].Item4));
                Assert.That(BodyOf(after[i].name).GetComponent<MeshFilter>().sharedMesh, Is.EqualTo(Resources.GetBuiltinResource<Mesh>("Sphere.fbx")), "新しい見た目で作る");
            }

            Assert.That(GlowOf("a"), Is.GreaterThan(0.9f));
        }

        private FurnitureBuilder CreateBuilder(string meshName)
        {
            var mesh = Resources.GetBuiltinResource<Mesh>(meshName);
            return new FurnitureBuilder(null, new BlockFactory(mesh, material), mesh, material);
        }

        /// <summary>足元の板の赤み。光る縁取りは 1、ふだんの影はもっと暗い。</summary>
        private float GlowOf(string id)
        {
            var properties = new MaterialPropertyBlock();
            root.Find(id).Find("Shadow").GetComponent<Renderer>().GetPropertyBlock(properties);
            return properties.GetColor("_Color").r;
        }

        private Color ColorOf(string id) => BodyOf(id).sharedMaterials[0].color;

        private Renderer BodyOf(string id) => root.Find(id).GetComponentsInChildren<Renderer>().First(renderer => renderer.name != "Shadow");

        private string[] Names() => root.Cast<Transform>().Select(child => child.name).ToArray();
    }
}
