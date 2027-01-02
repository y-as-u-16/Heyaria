using System.Linq;
using Heyaria.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Heyaria.Editor
{
    /// <summary>
    /// 人の目線で見る部屋を作り、光を焼き込む。上から見る部屋の光を変えないように、写したシーンの中で焼き込んで、結果だけを使う。
    /// </summary>
    internal static class EyeLevelBuilder
    {
        public const string RootName = "Eye Level Room";

        private const string BakeScenePath = "Assets/EyeLevelBake.unity";
        private const string BakeFolder = "Assets/EyeLevelBake";
        private const string FolderName = "EyeLevel";

        // 壁や天井のすぐ近くまで寄れるので、上から見る部屋（14）より細かくする
        private const float TexelsPerCell = 20f;

        /// <param name="scenePath">部屋の画面のシーン。上から見る部屋は、もう作ってあるもの。</param>
        /// <param name="plan">間取り。</param>
        /// <param name="roomFolder">部屋の見た目の置き場所。</param>
        /// <param name="layer">部屋の描画レイヤー。</param>
        /// <param name="furnitureLayer">家具を照らす光の描画レイヤー。</param>
        public static void Build(string scenePath, RoomPlan plan, string roomFolder, uint layer, uint furnitureLayer)
        {
            EditorSceneManager.SaveScene(EditorSceneManager.OpenScene(scenePath), BakeScenePath, true);
            try
            {
                BakeLooks(EditorSceneManager.OpenScene(BakeScenePath), plan, roomFolder, layer, furnitureLayer);
            }
            finally
            {
                var scene = EditorSceneManager.OpenScene(scenePath);
                AssetDatabase.DeleteAsset(BakeScenePath);
                AssetDatabase.DeleteAsset(BakeFolder);
                foreach (var old in scene.GetRootGameObjects().Where(root => root.name == RootName)) Object.DestroyImmediate(old);
            }

            Place(BuildRoom(LookStyle.All()[0], plan, roomFolder, layer, furnitureLayer));
        }

        /// <summary>すべての雰囲気の光を焼き込んで、上から見るときの見た目につなぐ。開いているシーンは、あとで捨てるものにする。</summary>
        /// <param name="bakeScene">焼き込みに使うシーン。</param>
        /// <inheritdoc cref="Build"/>
        public static void BakeLooks(Scene bakeScene, RoomPlan plan, string roomFolder, uint layer, uint furnitureLayer)
        {
            foreach (var style in LookStyle.All().Where(style => style.EyeLevel != null))
            {
                LookAssets.CreateMaterials(style, style.EyeLevel.Materials);
                RemoveRooms(bakeScene);
                var room = BuildRoom(style, plan, roomFolder, layer, furnitureLayer);
                Bake(plan, style, room.transform, $"{roomFolder}/{FolderName}/Lighting.lighting");
                SaveLook(style, room, $"{roomFolder}/{style.Name}");
            }
        }

        public static BakedRoom BuildRoom(LookStyle style, RoomPlan plan, string roomFolder, uint layer, uint furnitureLayer)
        {
            return new EyeLevelSceneBuilder(plan, style, $"{roomFolder}/{FolderName}", layer, furnitureLayer).Build(RootName);
        }

        public static void RemoveRooms(Scene scene)
        {
            foreach (var room in scene.GetRootGameObjects().Where(root => root.GetComponent<BakedRoom>() != null)) Object.DestroyImmediate(room);
        }

        private static void Bake(RoomPlan plan, LookStyle style, Transform room, string settingsPath)
        {
            RoomBaker.AddProbes(plan, room);
            RoomBaker.SetSky(style);
            Lightmapping.lightingSettings = LookAssets.Save(RoomBaker.CreateSettings(TexelsPerCell), settingsPath);
            var lights = CreateLights(plan, style.EyeLevel);
            var sun = RoomBaker.CreateSun(style.Light, style.EyeLevel.SunIntensity);
            try
            {
                if (!Lightmapping.Bake()) throw new System.InvalidOperationException("人の目線の部屋の、光の焼き込みに失敗しました");
            }
            finally
            {
                Object.DestroyImmediate(sun);
                Object.DestroyImmediate(lights);
            }
        }

        private static GameObject CreateLights(RoomPlan plan, EyeLevelFinish finish)
        {
            const float gap = 0.3f, margin = 0.2f, below = 0.08f, lampRatio = 1.6f;
            const float middle = (RoomMeshes.WindowBottom + RoomMeshes.WindowTop) / 2f;
            var root = new GameObject("Eye Level Lights");
            foreach (var window in plan.Windows)
            {
                var outward = RoomPlan.OutwardOf(window.Side);
                var size = new Vector2(window.To - window.From - margin, RoomMeshes.WindowTop - RoomMeshes.WindowBottom - margin);
                var light = CreatePanel(root.transform, window.At(window.Middle, middle) - outward * gap, Quaternion.LookRotation(-outward), size);
                light.color = finish.WindowLightColor;
                // 広い窓ほど部屋が白く飛ぶので、どの窓も光の量をそろえる
                light.intensity = finish.WindowLightIntensity / size.x;
            }

            foreach (var lamp in EyeLevelLamp.For(plan.Room.Id))
            {
                // 点の光を天井の近くに置くと、天井だけが白く飛ぶ
                var position = lamp.Center + Vector3.down * (lamp.Thickness + below);
                var light = CreatePanel(root.transform, position, Quaternion.LookRotation(Vector3.down), Vector2.one * (lamp.Radius * lampRatio));
                light.color = finish.LampLightColor;
                light.intensity = finish.LampLightIntensity * lamp.Boost;
            }

            return root;
        }

        private static Light CreatePanel(Transform parent, Vector3 position, Quaternion rotation, Vector2 size)
        {
            var light = new GameObject("Panel", typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.SetPositionAndRotation(position, rotation);
            light.type = LightType.Rectangle;
            light.lightmapBakeType = LightmapBakeType.Baked;
            light.areaSize = size;
            light.range = 30f;
            light.shadows = LightShadows.Soft;
            return light;
        }

        /// <summary>焼き込んだ光を、上から見るときの見た目につなぐ。家具と映り込みは同じものを使う。</summary>
        private static void SaveLook(LookStyle style, BakedRoom room, string styleFolder)
        {
            var above = AssetDatabase.LoadAssetAtPath<RoomLook>($"{styleFolder}/Look.asset");
            var source = new SerializedObject(above);
            var reflection = (Texture)source.FindProperty("reflection").objectReferenceValue;
            var look = RoomLookSaver.Save(style, room, above.Furniture, $"{styleFolder}/{FolderName}", false, reflection);
            var serialized = new SerializedObject(look);
            serialized.FindProperty("lightIntensity").floatValue = style.EyeLevel.FurnitureIntensity;
            serialized.FindProperty("lightRotation").quaternionValue = style.EyeLevel.FurnitureLightRotation;
            serialized.FindProperty("castsShadows").boolValue = true;
            Dim((LightProbes)serialized.FindProperty("lightProbes").objectReferenceValue, style.EyeLevel.FurnitureAmbient);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            source.FindProperty("eyeLevel").objectReferenceValue = look;
            source.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>四方からの光が強いと家具の影が消えるので、家具だけに届く分を弱める。床と壁は変わらない。</summary>
        private static void Dim(LightProbes probes, float strength)
        {
            probes.bakedProbes = probes.bakedProbes.Select(probe => probe * strength).ToArray();
            EditorUtility.SetDirty(probes);
        }

        /// <summary>隠したままシーンに置く。人の目線に切り替えたときだけ見せる。</summary>
        private static void Place(BakedRoom room)
        {
            room.gameObject.SetActive(false);
            var screen = new SerializedObject(Object.FindAnyObjectByType<RoomScreen>());
            screen.FindProperty("eyeLevelRoom").objectReferenceValue = room;
            screen.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(room.gameObject.scene);
            EditorSceneManager.SaveScene(room.gameObject.scene);
            AssetDatabase.SaveAssets();
        }
    }
}
