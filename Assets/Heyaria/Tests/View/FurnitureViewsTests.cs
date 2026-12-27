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

        private static readonly Furniture Plant = new Furniture("plant", "植物", 1, 1, limit: 3);

        private Transform root;
        private Material material;
        private RoomController controller;
        private FurnitureViews views;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Room").transform;
            material = new Material(Shader.Find("Heyaria/Contact Shadow"));
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            controller = new RoomController(Layout(Place("a", Box, 2, 2)), Portrait);
            views = new FurnitureViews(controller.Layout, new FurnitureBuilder(null, new BlockFactory(cube, material), cube, material), root);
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
            controller.AddAccessory(Plant);
            views.Follow(controller, Frame);

            var plant = root.Find("plant-1");
            Assert.That(plant, Is.Not.Null);
            Assert.That(plant.position.y, Is.GreaterThan(1f));
            for (var i = 0; i < 120; i++) views.Follow(controller, Frame);
            Assert.That(plant.position.y, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void 選んだ小物をしまうと消えて同じ名前でまた足せる()
        {
            controller.AddAccessory(Plant);
            controller.Select("plant-1");
            views.Follow(controller, Frame);

            controller.PutAwaySelected();
            views.Follow(controller, Frame);
            Assert.That(Names(), Is.EqualTo(new[] { "a" }));

            controller.AddAccessory(Plant);
            views.Follow(controller, Frame);
            Assert.That(Names(), Is.EqualTo(new[] { "a", "plant-1" }));
        }

        private string[] Names() => root.Cast<Transform>().Select(child => child.name).ToArray();
    }
}
