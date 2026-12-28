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

        private static IEnumerable<string> OtherStyleIds => StyleIds.Where(id => id != "nordic");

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
        public void 材質と光の作り直し忘れが無い(string styleId)
        {
            var style = LookStyle.All().Single(item => item.Id == styleId);
            foreach (var wanted in style.Materials.Concat(style.EyeLevel.Materials))
            {
                var saved = LookAssets.Load(style, wanted);
                // 明るい材質の色は 1 を超えるので、16 進の文字列にすると違いが丸められて消える
                Assert.That(Vector4.Distance(saved.color, wanted.Tint), Is.LessThan(0.001f), wanted.Name);
                Assert.That(Vector4.Distance(saved.GetColor("_EmissionColor"), wanted.Glow > 0f ? wanted.Color * wanted.Glow : Color.black), Is.LessThan(0.001f), wanted.Name);
                Assert.That(saved.GetFloat("_Metallic"), Is.EqualTo(wanted.Metallic).Within(0.001f), wanted.Name);
                Assert.That(saved.GetFloat("_Smoothness"), Is.EqualTo(wanted.Smoothness).Within(0.001f), wanted.Name);
                Assert.That(saved.mainTexture == null ? null : saved.mainTexture.name, Is.EqualTo(wanted.Pattern.Texture == null ? null : $"{wanted.Pattern.Texture}_diff"), wanted.Name);
            }

            Assert.That(new SerializedObject(LookOf(styleId).EyeLevel).FindProperty("lightIntensity").floatValue, Is.EqualTo(style.EyeLevel.FurnitureIntensity));
        }

        [TestCaseSource(nameof(StyleIds))]
        public void 部屋の部品と見た目の数が合っている(string styleId)
        {
            Assert.That(new SerializedObject(LookOf(styleId)).FindProperty("surfaces").arraySize, Is.EqualTo(room.Surfaces.Count),
                "Heyaria > 部屋の見た目を作り直す を実行する");
        }

        [TestCaseSource(nameof(OtherStyleIds))]
        public void 着せ替えると床と光が変わり戻すと元どおりになる(string other)
        {
            Wear("nordic");
            var before = Describe();

            Wear(other);
            Assert.That(Describe().Zip(before, (a, b) => Equals(a, b)), Has.None.True);

            Wear("nordic");
            Assert.That(Describe(), Is.EqualTo(before));
        }

        [TestCaseSource(nameof(StyleIds))]
        public void 部屋のすべての部品に材質と光の割り当てが入る(string styleId)
        {
            foreach (var surface in room.Surfaces)
            {
                surface.sharedMaterial = null;
                surface.lightmapIndex = -1;
                surface.lightmapScaleOffset = Vector4.zero;
            }

            Wear(styleId);

            var expected = new SerializedObject(LookOf(styleId)).FindProperty("surfaces");
            for (var i = 0; i < room.Surfaces.Count; i++)
            {
                var (surface, wanted) = (room.Surfaces[i], expected.GetArrayElementAtIndex(i));
                Assert.That(surface.sharedMaterial, Is.EqualTo(wanted.FindPropertyRelative("material").objectReferenceValue), surface.name);
                Assert.That(surface.lightmapIndex, Is.EqualTo(wanted.FindPropertyRelative("lightmapIndex").intValue), surface.name);
                Assert.That(surface.lightmapScaleOffset, Is.EqualTo(wanted.FindPropertyRelative("lightmapScaleOffset").vector4Value), surface.name);
            }
        }

        [TestCaseSource(nameof(OtherStyleIds))]
        public void 着せ替えても部屋の形は変わらない(string other)
        {
            Mesh[] Meshes() => room.Surfaces.Select(surface => surface.GetComponent<MeshFilter>().sharedMesh).ToArray();
            Wear("nordic");
            var before = Meshes();

            Wear(other);

            Assert.That(Meshes(), Is.EqualTo(before));
        }

        private static RoomLook LookOf(string styleId)
        {
            return SampleRoom.Looks.Single(look => look.StyleId == styleId);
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
