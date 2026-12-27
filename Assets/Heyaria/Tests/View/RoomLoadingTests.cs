using System.Linq;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View.Tests
{
    public class RoomLoadingTests
    {
        private const string Furniture = "{ \"furniture\": [] }";

        [Test]
        public void サンプルの部屋を読める()
        {
            var isLoaded = RoomLoading.TryLoad(ReadData("furniture.json"), ReadData("Rooms/1ldk-a.json"), out var catalog, out var layout, out _);

            Assert.That(isLoaded, Is.True);
            Assert.That(layout.Room.Id, Is.EqualTo("1ldk-a"));
            Assert.That(catalog.Furniture, Is.Not.Empty);
        }

        [TestCase(Furniture, "{ 壊れた JSON")]
        [TestCase(Furniture, "{}")]
        [TestCase(Furniture, "")]
        [TestCase("", "{}")]
        [TestCase(null, "{}")]
        [TestCase(Furniture, null)]
        public void 読めないデータは例外にせず理由を返す(string furnitureJson, string roomJson)
        {
            var isLoaded = RoomLoading.TryLoad(furnitureJson, roomJson, out _, out var layout, out var error);

            Assert.That(isLoaded, Is.False);
            Assert.That(layout, Is.Null);
            Assert.That(error, Is.Not.Empty);
        }

        [Test]
        public void 読めない雰囲気は飛ばして読めたものだけを返す()
        {
            var isLoaded = RoomLoading.TryLoadStyles(new[] { null, ReadData("Styles/hotel.json"), "{ 壊れた JSON", "{}" }, SampleRoom.Catalog, out var styles, out var error);

            Assert.That(isLoaded, Is.True);
            Assert.That(styles.Select(style => style.Id), Is.EqualTo(new[] { "hotel" }));
            Assert.That(error.Split('\n'), Has.Length.EqualTo(3), "飛ばした理由をすべて残す");
        }

        [Test]
        public void すべて読めれば理由は空()
        {
            Assert.That(RoomLoading.TryLoadStyles(new[] { ReadData("Styles/nordic.json"), ReadData("Styles/hotel.json") }, SampleRoom.Catalog, out _, out var error), Is.True);
            Assert.That(error, Is.Empty);
        }

        [Test]
        public void 雰囲気が一つも読めなければ理由を返す()
        {
            foreach (var jsons in new[] { new string[0], new string[] { null }, new[] { "{}" } })
            {
                Assert.That(RoomLoading.TryLoadStyles(jsons, SampleRoom.Catalog, out var styles, out var error), Is.False);
                Assert.That(styles, Is.Empty);
                Assert.That(error, Is.Not.Empty);
            }
        }

        [Test]
        public void 部屋のシーンに必要な参照がすべて入っている()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Room.unity", OpenSceneMode.Single);
            try
            {
                var property = new SerializedObject(Object.FindAnyObjectByType<RoomScreen>()).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;

                    Assert.That(property.objectReferenceValue, Is.Not.Null, property.name);
                }

                var panel = Object.FindAnyObjectByType<UIDocument>().panelSettings;
                Assert.That(panel, Is.Not.Null, "パネルの設定");
                Assert.That(panel.themeStyleSheet, Is.Not.Null, "パネルのスタイル");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static string ReadData(string name) => AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Heyaria/Data/{name}").text;
    }
}
