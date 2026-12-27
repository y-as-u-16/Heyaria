using System.Collections.Generic;
using System.Linq;
using Heyaria.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Heyaria.View.Tests
{
    /// <summary>雰囲気ごとの見た目が欠けずにそろい、着せ替えて元に戻せるか。</summary>
    public class RoomLookTests
    {
        private BakedRoom room;
        private Light light;
        private Camera camera;

        private static IEnumerable<string> StyleIds => LookStyle.All().Select(style => style.Id);

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Room.unity", OpenSceneMode.Single);
            room = Object.FindAnyObjectByType<BakedRoom>();
            light = GameObject.Find("Furniture Light").GetComponent<Light>();
            camera = Camera.main;
        }

        [TearDown]
        public void TearDown() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [TestCaseSource(nameof(StyleIds))]
        public void 見た目の素材が欠けていない(string styleId)
        {
            var property = new SerializedObject(LookOf(styleId)).GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference) continue;

                Assert.That(property.objectReferenceValue, Is.Not.Null, property.propertyPath);
            }
        }

        [TestCaseSource(nameof(StyleIds))]
        public void 部屋の部品と見た目の数が合っている(string styleId)
        {
            Assert.That(new SerializedObject(LookOf(styleId)).FindProperty("surfaces").arraySize, Is.EqualTo(room.Surfaces.Count),
                "Heyaria > 部屋の見た目を作り直す を実行する");
        }

        [Test]
        public void 着せ替えると床と光が変わり戻すと元どおりになる()
        {
            Wear("nordic");
            var before = Describe();

            Wear("hotel");
            var hotel = Describe();
            Assert.That(hotel.Zip(before, (a, b) => Equals(a, b)), Has.None.True);

            Wear("nordic");
            Assert.That(Describe(), Is.EqualTo(before));
        }

        [Test]
        public void 着せ替えても部屋の形は変わらない()
        {
            Mesh[] Meshes() => room.Surfaces.Select(surface => surface.GetComponent<MeshFilter>().sharedMesh).ToArray();
            Wear("nordic");
            var before = Meshes();

            Wear("hotel");

            Assert.That(Meshes(), Is.EqualTo(before));
        }

        private static RoomLook LookOf(string styleId)
        {
            return AssetDatabase.FindAssets("t:RoomLook").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<RoomLook>)
                .Single(look => look.StyleId == styleId);
        }

        private void Wear(string styleId)
        {
            var look = LookOf(styleId);
            room.Wear(look);
            look.LightUp(light, camera);
        }

        private object[] Describe()
        {
            return new object[]
            {
                room.Surfaces.First(surface => surface.name == "Floor").sharedMaterial,
                LightmapSettings.lightmaps[0].lightmapColor,
                LightmapSettings.lightProbes,
                RenderSettings.customReflectionTexture,
                light.color,
                light.intensity,
                light.transform.rotation,
                camera.backgroundColor,
            };
        }
    }
}
