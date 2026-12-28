using System.Collections.Generic;
using System.Linq;
using Heyaria.Editor;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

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

        private static IEnumerable<string> StyleIds => LookStyle.All().Select(style => style.Id);

        private static RoomLook Nordic => LookOf("nordic");

        [SetUp]
        public void SetUp()
        {
            var roots = EditorSceneManager.OpenScene("Assets/Scenes/Room.unity", OpenSceneMode.Single).GetRootGameObjects();
            above = roots.Single(root => root.name == "Baked Room").GetComponent<BakedRoom>();
            inside = roots.Single(root => root.name == "Eye Level Room").GetComponent<BakedRoom>();
            light = GameObject.Find("Furniture Light").GetComponent<Light>();
            camera = Camera.main;
            WearAbove(Nordic);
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

        [TestCaseSource(nameof(StyleIds))]
        public void 中に入ると部屋と光が入れ替わり戻ると元どおりになる(string styleId)
        {
            var look = LookOf(styleId);
            WearAbove(look);
            var before = Describe();

            Assert.That(mode.TryEnter(SampleRoom.Layout, look, ViewTestRooms.Portrait), Is.True);
            Assert.That(mode.IsOn, Is.True);
            Assert.That(Describe().Zip(before, Equals), Has.None.True);
            Assert.That(camera.transform.position.y, Is.EqualTo(EyeCamera.Height));

            mode.Leave(look);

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
        public void 上に戻って雰囲気を替えてから入ると替えた雰囲気になる()
        {
            var seen = new List<object[]>();
            foreach (var look in SampleRoom.Looks)
            {
                WearAbove(look);
                mode.TryEnter(SampleRoom.Layout, look, ViewTestRooms.Portrait);
                seen.Add(LookInside());
                mode.Leave(look);
            }

            for (var part = 0; part < seen[0].Length; part++) Assert.That(seen.Select(parts => parts[part]), Is.Unique);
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
            var unfinished = ScriptableObject.CreateInstance<RoomLook>();

            foreach (var look in SampleRoom.Looks) Assert.That(mode.IsReadyFor(room, look), Is.True, look.StyleId);
            Assert.That(mode.IsReadyFor(room, unfinished), Is.False);
            Object.DestroyImmediate(unfinished);
            Assert.That(mode.IsReadyFor(ViewTestRooms.Layout().Room, Nordic), Is.False);
            Assert.That(new EyeLevelMode(camera, light, above, null, 10f).IsReadyFor(room, Nordic), Is.False);
        }

        [Test]
        public void 人の目線の部屋の素材が欠けず部品の数も合っている()
        {
            var looks = SampleRoom.Looks.Select(look => look.EyeLevel).ToList();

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
        public void どの画質でも床と壁が家具の影を受ける()
        {
            var shadows = inside.GetComponentsInChildren<MeshRenderer>(true).Where(part => part.sharedMaterial.shader.name == "Heyaria/Room Shadow").ToList();
            var across = new Vector2(SampleRoom.Layout.Room.Map.Width, SampleRoom.Layout.Room.Map.Depth).magnitude;

            Assert.That(shadows.Select(part => part.name), Is.EquivalentTo(new[] { "Floor Shadow", "Walls Shadow" }));
            // モバイル用の設定では、半透明の順番で描く面に影が届かない
            Assert.That(shadows.Select(part => part.sharedMaterial.renderQueue), Is.All.LessThanOrEqualTo((int)RenderQueue.GeometryLast));
            for (var level = 0; level < QualitySettings.count; level++)
            {
                var pipeline = new SerializedObject(QualitySettings.GetRenderPipelineAssetAt(level));
                Assert.That(pipeline.FindProperty("m_MainLightShadowsSupported").boolValue, Is.True, pipeline.targetObject.name);
                Assert.That(pipeline.FindProperty("m_ShadowDistance").floatValue, Is.GreaterThan(across), pipeline.targetObject.name);
            }
        }

        [Test]
        public void 影を重ねるシェーダーが組み立てられ影の分け方の違う画質にも合う()
        {
            var material = inside.GetComponentsInChildren<MeshRenderer>(true).First(part => part.name == "Floor Shadow").sharedMaterial;

            foreach (var keyword in new[] { "_MAIN_LIGHT_SHADOWS", "_MAIN_LIGHT_SHADOWS_CASCADE" })
            {
                Assert.That(material.shader.keywordSpace.FindKeyword(keyword).isValid, Is.True, keyword);
            }

            ShaderUtil.CompilePass(material, 0, true);
            Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False);
        }

        [TestCaseSource(nameof(StyleIds))]
        public void 背の高い家具の影が間の壁を越えて隣の部屋に出ない(string styleId)
        {
            var look = LookOf(styleId);
            var style = StyleOf(styleId);
            const float wallThickness = 1f;
            var saved = new SerializedObject(look.EyeLevel).FindProperty("lightRotation").quaternionValue;
            var direction = saved * Vector3.forward;
            var tallest = style.Furniture.Max(recipe => look.Furniture.Find(recipe.FurnitureId).Body.GetComponent<MeshFilter>().sharedMesh.bounds.max.y);

            Assert.That(tallest * Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.z)) / -direction.y, Is.LessThan(wallThickness));
            Assert.That(Quaternion.Angle(saved, style.EyeLevel.FurnitureLightRotation), Is.LessThan(0.1f));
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

        private static RoomLook LookOf(string styleId) => SampleRoom.Looks.Single(look => look.StyleId == styleId);

        private static LookStyle StyleOf(string styleId) => LookStyle.All().Single(style => style.Id == styleId);

        private void WearAbove(RoomLook look)
        {
            above.Wear(look);
            look.LightUp(light, camera);
        }

        private object[] LookInside()
        {
            Material MaterialOf(string part) => inside.Surfaces.Single(surface => surface.name == part).sharedMaterial;
            return new object[] { MaterialOf(EyeLevelParts.Walls), MaterialOf(EyeLevelParts.Outside), MaterialOf(EyeLevelParts.Lamps), LightmapSettings.lightmaps[0].lightmapColor, LightmapSettings.lightProbes };
        }

        private object[] Describe()
        {
            return new object[]
            {
                above.gameObject.activeSelf,
                inside.gameObject.activeSelf,
                LightmapSettings.lightmaps[0].lightmapColor,
                LightmapSettings.lightProbes,
                light.intensity,
                light.shadows,
                light.transform.rotation,
                camera.nearClipPlane,
                camera.fieldOfView,
            };
        }
    }
}
