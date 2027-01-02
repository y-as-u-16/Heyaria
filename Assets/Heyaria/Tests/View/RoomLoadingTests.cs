using System.Collections.Generic;
using System.Linq;
using Heyaria.Editor;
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
            var isLoaded = RoomLoading.TryLoadStyles(new[] { null, ReadData("Styles/hotel.json"), "{ 壊れた JSON", "{}" }, SampleRoom.Looks, SampleRoom.Catalog, out var styles, out var error);

            Assert.That(isLoaded, Is.True);
            Assert.That(styles.Select(style => style.Id), Is.EqualTo(new[] { "hotel" }));
            Assert.That(error.Split('\n'), Has.Length.EqualTo(3), "飛ばした理由をすべて残す");
        }

        [Test]
        public void すべて読めれば理由は空()
        {
            var jsons = new[] { "nordic", "hotel", "classic" }.Select(id => ReadData($"Styles/{id}.json")).ToArray();

            Assert.That(RoomLoading.TryLoadStyles(jsons, SampleRoom.Looks, SampleRoom.Catalog, out _, out var error), Is.True);
            Assert.That(error, Is.Empty);
        }

        [Test]
        public void 雰囲気が一つも読めなければ理由を返す()
        {
            foreach (var jsons in new[] { new string[0], new string[] { null }, new[] { "{}" } })
            {
                Assert.That(RoomLoading.TryLoadStyles(jsons, SampleRoom.Looks, SampleRoom.Catalog, out var styles, out var error), Is.False);
                Assert.That(styles, Is.Empty);
                Assert.That(error, Is.Not.Empty);
            }
        }

        [Test]
        public void 見た目の無い雰囲気は飛ばし全部無ければ理由を返す()
        {
            var jsons = new[] { ReadData("Styles/nordic.json"), ReadData("Styles/hotel.json") };
            var hotelOnly = new[] { null, SampleRoom.Looks.Single(look => look.StyleId == "hotel") };

            Assert.That(RoomLoading.TryLoadStyles(jsons, hotelOnly, SampleRoom.Catalog, out var styles, out var error), Is.True);
            Assert.That(styles.Select(style => style.Id), Is.EqualTo(new[] { "hotel" }));
            Assert.That(error, Does.Contain("nordic"));

            Assert.That(RoomLoading.TryLoadStyles(jsons, new RoomLook[0], SampleRoom.Catalog, out styles, out error), Is.False);
            Assert.That(styles, Is.Empty);
            Assert.That(error, Does.Contain("nordic").And.Contain("hotel"));
        }

        [Test]
        public void 読めない依頼は飛ばして残りで遊べる()
        {
            var requests = RoomLoading.LoadRequests(new[] { null, ReadData("Requests/sota.json"), "{ 壊れた JSON" }, new[] { SampleRoom.Layout.Room }, SampleRoom.Catalog, out var error);

            Assert.That(requests.Select(request => request.Id), Is.EqualTo(new[] { "sota" }));
            Assert.That(error.Split('\n'), Has.Length.EqualTo(2));
        }

        [Test]
        public void 部屋のシーンに必要な参照がすべて入っている()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Room.unity", OpenSceneMode.Single);
            try
            {
                var roomScreen = new SerializedObject(Object.FindAnyObjectByType<RoomScreen>());
                var ids = LookStyle.All().Select(style => style.Id).ToArray();
                Assert.That(roomScreen.FindProperty("roomData").objectReferenceValue.name, Is.EqualTo("1ldk-a"), "前の版の部屋を開く間取り");
                Assert.That(AssetsIn(roomScreen, "otherRoomData").Select(asset => asset.name), Is.EqualTo(new[] { "1ldk-b" }), "ほかの間取り");
                Assert.That(AssetsIn(roomScreen, "styleData").Select(asset => asset.name), Is.EqualTo(ids), "雰囲気のデータ");
                Assert.That(AssetsIn(roomScreen, "looks").Cast<RoomLook>().Select(look => look.StyleId), Is.EqualTo(ids), "雰囲気の見た目");
                Assert.That(AssetsIn(roomScreen, "requestData").Select(asset => asset.name), Is.EqualTo(SampleRoom.Requests.Select(request => request.Id)), "依頼のデータ");

                var property = roomScreen.GetIterator();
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

        private static IEnumerable<Object> AssetsIn(SerializedObject target, string name)
        {
            var array = target.FindProperty(name);
            return Enumerable.Range(0, array.arraySize).Select(i => array.GetArrayElementAtIndex(i).objectReferenceValue);
        }

        private static string ReadData(string name) => AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Heyaria/Data/{name}").text;
    }
}
