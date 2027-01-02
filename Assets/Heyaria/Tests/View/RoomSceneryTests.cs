using System.Collections.Generic;
using System.Linq;
using Heyaria.Editor;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Heyaria.View.Tests
{
    /// <summary>シーンに置いていない間取りの見た目と、間取りを替えたときの入れ替え。</summary>
    public class RoomSceneryTests
    {
        private const string RebuildHint = "間取りを変えたら、Heyaria > ほかの間取りの見た目を作り直す を実行する";

        private static readonly Room First = SampleRoom.Layout.Room;
        private static readonly Room Second = SampleRoom.LayoutB.Room;

        private BakedRoom above;
        private BakedRoom inside;
        private GameObject parent;
        private RoomScenery scenery;

        private static IEnumerable<string> StyleIds => LookStyle.All().Select(style => style.Id);

        private static RoomStage Stage => RoomStage.Load(Second.Id);

        [SetUp]
        public void SetUp()
        {
            var roots = EditorSceneManager.OpenScene("Assets/Scenes/Room.unity", OpenSceneMode.Single).GetRootGameObjects();
            above = roots.Single(root => root.name == "Baked Room").GetComponent<BakedRoom>();
            inside = roots.Single(root => root.name == "Eye Level Room").GetComponent<BakedRoom>();
            parent = new GameObject("Parent");
            scenery = new RoomScenery(above, inside, SampleRoom.Looks.ToList(), parent.transform);
        }

        [TearDown]
        public void TearDown()
        {
            scenery.Dispose();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void 読み込む部屋が今の間取りと合っている()
        {
            Assert.That(Stage.AboveRoom.IsMadeFrom(Second), Is.True, RebuildHint);
            Assert.That(Stage.EyeLevelRoom.IsMadeFrom(Second), Is.True, RebuildHint);
        }

        [TestCaseSource(nameof(StyleIds))]
        public void どの雰囲気も上からと中からの見た目がそろっている(string styleId)
        {
            var look = Stage.Looks.Single(item => item.StyleId == styleId);
            foreach (var (shown, room) in new[] { (look, Stage.AboveRoom), (look.EyeLevel, Stage.EyeLevelRoom) })
            {
                var saved = new SerializedObject(shown);
                Assert.That(saved.FindProperty("surfaces").arraySize, Is.EqualTo(room.Surfaces.Count), RebuildHint);
                Assert.That(saved.FindProperty("lightmaps").arraySize, Is.GreaterThan(0));
                Assert.That(shown.Furniture, Is.Not.Null);
                foreach (var name in new[] { "lightProbes", "reflection" }) Assert.That(saved.FindProperty(name).objectReferenceValue, Is.Not.Null, name);
            }

            Assert.That(look.Thumbnail, Is.Not.Null);
            Assert.That(look.Furniture, Is.SameAs(SampleRoom.Looks.Single(item => item.StyleId == styleId).Furniture), "家具は間取りごとに作り直さない");
        }

        [Test]
        public void 部屋の部品にメッシュとマテリアルが欠けていない()
        {
            foreach (var filter in new[] { Stage.AboveRoom, Stage.EyeLevelRoom }.SelectMany(room => room.GetComponentsInChildren<MeshFilter>(true)))
            {
                Assert.That(filter.sharedMesh, Is.Not.Null, filter.name);
                Assert.That(filter.GetComponent<Renderer>().sharedMaterial, Is.Not.Null, filter.name);
            }
        }

        [Test]
        public void 起動を遅くしないようにシーンからは参照しない()
        {
            var used = AssetDatabase.GetDependencies("Assets/Scenes/Room.unity", true);

            Assert.That(used.Where(path => path.Contains($"Rooms/{Second.Id}/") || path.Contains("RoomStages/")), Is.Empty);
        }

        [Test]
        public void 間取りを替えると見た目が入れ替わり戻すとシーンの部屋に戻る()
        {
            var nordic = SampleRoom.Styles[0];
            Assert.That(scenery.TryUse(First), Is.True);
            Assert.That(scenery.Above, Is.SameAs(above));
            var firstLook = scenery.LookOf(nordic);

            Assert.That(scenery.TryUse(Second), Is.True);
            Assert.That(above.gameObject.activeSelf, Is.False);
            Assert.That(scenery.Above.gameObject.activeInHierarchy, Is.True);
            Assert.That(scenery.EyeLevel.gameObject.activeSelf, Is.False);
            Assert.That(scenery.LookOf(nordic), Is.Not.SameAs(firstLook));

            Assert.That(scenery.TryUse(First), Is.True);
            Assert.That(above.gameObject.activeSelf, Is.True);
            Assert.That(scenery.LookOf(nordic), Is.SameAs(firstLook));
            Assert.That(parent.transform.childCount, Is.Zero, "使わない間取りを残さない");
        }

        [Test]
        public void 見た目の無い間取りでは使えず家具の見た目だけを使い回す()
        {
            Assert.That(scenery.TryUse(ViewTestRooms.Layout().Room), Is.False);
            Assert.That(above.gameObject.activeSelf, Is.False);
            Assert.That(scenery.LookOf(SampleRoom.Styles[0]).Furniture, Is.Not.Null);
        }
    }
}
