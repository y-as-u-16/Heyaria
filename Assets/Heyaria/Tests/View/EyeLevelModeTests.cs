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
    /// <summary>シーンに置いた部屋で、人の目線に切り替えて戻せるか。</summary>
    public class EyeLevelModeTests
    {
        private BakedRoom above;
        private BakedRoom inside;
        private Light light;
        private Camera camera;
        private EyeLevelMode mode;

        private static RoomLook Nordic => SampleRoom.Looks.Single(look => look.StyleId == "nordic");

        [SetUp]
        public void SetUp()
        {
            var roots = EditorSceneManager.OpenScene("Assets/Scenes/Room.unity", OpenSceneMode.Single).GetRootGameObjects();
            above = roots.Single(root => root.name == "Baked Room").GetComponent<BakedRoom>();
            inside = roots.Single(root => root.name == "Eye Level Room").GetComponent<BakedRoom>();
            light = GameObject.Find("Furniture Light").GetComponent<Light>();
            camera = Camera.main;
            above.Wear(Nordic);
            Nordic.LightUp(light, camera);
            camera.fieldOfView = OrbitCamera.FieldOfView;
            mode = new EyeLevelMode(camera, light, above, inside, 10f);
        }

        [TearDown]
        public void TearDown() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [Test]
        public void 初めは上から見る部屋だけが出ている()
        {
            Assert.That(above.gameObject.activeSelf, Is.True);
            Assert.That(inside.gameObject.activeSelf, Is.False);
            Assert.That(mode.IsOn, Is.False);
        }

        [Test]
        public void 中に入ると部屋と光が入れ替わり戻ると元どおりになる()
        {
            var before = Describe();

            Assert.That(mode.TryEnter(SampleRoom.Layout, Nordic, ViewTestRooms.Portrait), Is.True);
            Assert.That(mode.IsOn, Is.True);
            Assert.That(Describe().Zip(before, Equals), Has.None.True);
            Assert.That(camera.transform.position.y, Is.EqualTo(EyeCamera.Height));

            mode.Leave(Nordic);

            Assert.That(mode.IsOn, Is.False);
            Assert.That(Describe(), Is.EqualTo(before));
        }

        [Test]
        public void 立てる場所が無ければ何も変えない()
        {
            var before = Describe();
            var full = ViewTestRooms.Layout(new[] { "#####", "#...#", "#####" }, new GridPoint(3, 1), ViewTestRooms.Place("sofa", ViewTestRooms.Sofa, 1, 1));

            Assert.That(mode.TryEnter(full, Nordic, ViewTestRooms.Portrait), Is.False);

            Assert.That(mode.IsOn, Is.False);
            Assert.That(Describe(), Is.EqualTo(before));
        }

        [Test]
        public void 出て入り直すと前の場所から始まる()
        {
            mode.TryEnter(SampleRoom.Layout, Nordic, ViewTestRooms.Portrait);
            mode.Walk.Orbit(new Vector2(300f, 0f));
            var yaw = mode.Walk.Camera.Yaw;
            mode.Leave(Nordic);

            mode.TryEnter(SampleRoom.Layout, Nordic, ViewTestRooms.Portrait);

            Assert.That(mode.Walk.Camera.Yaw, Is.EqualTo(yaw));
        }

        [Test]
        public void 入る前から触れていた指を離しても歩き出さない()
        {
            mode.TryEnter(SampleRoom.Layout, Nordic, ViewTestRooms.Portrait);
            // 入口の床が見えるように下を向く
            mode.Walk.Orbit(new Vector2(0f, 400f));
            var center = ViewTestRooms.Portrait / 2f;

            mode.Read(new[] { new Finger(1, center, FingerPhase.Touching) });
            mode.Read(new[] { new Finger(1, center, FingerPhase.Lifted) });
            Assert.That(mode.Walk.IsWalking, Is.False);

            mode.Read(new List<Finger>());
            mode.Read(new[] { new Finger(2, center, FingerPhase.Touching) });
            mode.Read(new[] { new Finger(2, center, FingerPhase.Lifted) });
            Assert.That(mode.Walk.IsWalking, Is.True);
        }

        [Test]
        public void 人の目線を作った雰囲気と間取りでだけ使える()
        {
            var room = SampleRoom.Layout.Room;

            foreach (var look in SampleRoom.Looks) Assert.That(mode.IsReadyFor(room, look), Is.EqualTo(HasEyeLevel(look)), look.StyleId);
            Assert.That(mode.IsReadyFor(ViewTestRooms.Layout().Room, Nordic), Is.False);
            Assert.That(new EyeLevelMode(camera, light, above, null, 10f).IsReadyFor(room, Nordic), Is.False);
        }

        [Test]
        public void 人の目線の部屋の素材が欠けず部品の数も合っている()
        {
            var looks = SampleRoom.Looks.Where(HasEyeLevel).Select(look => look.EyeLevel).ToList();

            Assert.That(looks, Is.Not.Empty.And.All.Not.Null);
            foreach (var look in looks)
            {
                var serialized = new SerializedObject(look);
                Assert.That(serialized.FindProperty("surfaces").arraySize, Is.EqualTo(inside.Surfaces.Count));
                Assert.That(serialized.FindProperty("lightmaps").arraySize, Is.GreaterThan(0));
                AssertFilled(serialized.FindProperty("surfaces"), "material");
                AssertFilled(serialized.FindProperty("lightmaps"), null);
                foreach (var name in new[] { "furniture", "lightProbes", "reflection" }) Assert.That(serialized.FindProperty(name).objectReferenceValue, Is.Not.Null, name);
            }

            foreach (var filter in inside.GetComponentsInChildren<MeshFilter>(true)) Assert.That(filter.sharedMesh, Is.Not.Null, filter.name);
        }

        [Test]
        public void 部屋のどこに立ってどちらを見ても外が見えない()
        {
            inside.gameObject.SetActive(true);
            // メッシュの当たり判定は裏の面に当たらないので、面の向きの間違いも見つかる
            foreach (var filter in inside.GetComponentsInChildren<MeshFilter>()) filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            Physics.SyncTransforms();
            var map = SampleRoom.Layout.Room.Map;
            foreach (var cell in new CellRect(new GridPoint(0, 0), map.Width, map.Depth).Cells().Where(map.IsFloorAt))
            {
                var eye = new Vector3(cell.X + 0.5f, EyeCamera.Height, -(cell.Y + 0.5f));
                for (var pitch = -60; pitch <= 60; pitch += 20)
                {
                    for (var yaw = 3; yaw < 360; yaw += 10)
                    {
                        var isClosed = Physics.Raycast(eye, Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward, 100f);
                        Assert.That(isClosed, Is.True, $"{cell} から上下 {pitch} 度、向き {yaw} 度");
                    }
                }
            }
        }

        private static void AssertFilled(SerializedProperty array, string field)
        {
            for (var i = 0; i < array.arraySize; i++)
            {
                var element = array.GetArrayElementAtIndex(i);
                var reference = field == null ? element : element.FindPropertyRelative(field);
                Assert.That(reference.objectReferenceValue, Is.Not.Null, reference.propertyPath);
            }
        }

        private static bool HasEyeLevel(RoomLook look) => LookStyle.All().Single(style => style.Id == look.StyleId).EyeLevel != null;

        private object[] Describe()
        {
            return new object[]
            {
                above.gameObject.activeSelf,
                inside.gameObject.activeSelf,
                LightmapSettings.lightmaps[0].lightmapColor,
                LightmapSettings.lightProbes,
                light.intensity,
                camera.nearClipPlane,
                camera.fieldOfView,
            };
        }
    }
}
