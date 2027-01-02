using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using Heyaria.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Heyaria.Editor
{
    /// <summary>
    /// シーンに置いていない間取りの見た目を、雰囲気ごとに焼き込んで <see cref="RoomStage"/> にまとめる。
    /// 部屋の画面のシーンは変えない。家具は <see cref="RoomLookBuilder"/> で作ったものを使う。
    /// </summary>
    public static class RoomStageBuilder
    {
        private const string BakeScenePath = "Assets/RoomStageBake.unity";
        private const string BakeFolder = "Assets/RoomStageBake";
        private const string ResourceFolder = "Assets/Heyaria/Resources";

        private static readonly string[] RoomIds = { "1ldk-b" };

        [MenuItem("Heyaria/ほかの間取りの見た目を作り直す")]
        public static void Rebuild()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var catalog = RoomDataLoader.LoadCatalog(RoomLookBuilder.LoadText(RoomLookBuilder.FurniturePath).text);
            foreach (var id in RoomIds)
            {
                var layout = RoomDataLoader.LoadRoom(RoomLookBuilder.LoadText($"Assets/Heyaria/Data/Rooms/{id}.json").text, catalog);
                Build(layout, catalog);
            }
        }

        private static void Build(RoomLayout layout, FurnitureCatalog catalog)
        {
            var folder = $"{LookAssets.Root}/Rooms/{layout.Room.Id}";
            var plan = new RoomPlan(layout.Room);
            EditorSceneManager.SaveScene(EditorSceneManager.OpenScene(RoomLookBuilder.ScenePath), BakeScenePath, true);
            try
            {
                var scene = EditorSceneManager.OpenScene(BakeScenePath);
                var looks = LookStyle.All().Select(style => BakeLook(scene, plan, style, layout.WithStyle(RoomLookBuilder.LoadStyle(style, catalog)), folder)).ToList();
                var above = SavePrefab(Object.FindAnyObjectByType<BakedRoom>(), $"{folder}/Above Room.prefab");
                EyeLevelBuilder.BakeLooks(scene, plan, folder, RoomLookBuilder.RoomLayer, RoomLookBuilder.FurnitureLayer);
                var eyeLevel = SavePrefab(Object.FindAnyObjectByType<BakedRoom>(), $"{folder}/Eye Level Room.prefab");
                SaveStage(layout.Room.Id, above, eyeLevel, looks);
            }
            finally
            {
                EditorSceneManager.OpenScene(RoomLookBuilder.ScenePath);
                AssetDatabase.DeleteAsset(BakeScenePath);
                AssetDatabase.DeleteAsset(BakeFolder);
            }

            AssetDatabase.SaveAssets();
        }

        private static RoomLook BakeLook(Scene scene, RoomPlan plan, LookStyle style, RoomLayout layout, string folder)
        {
            EyeLevelBuilder.RemoveRooms(scene);
            var room = new RoomSceneBuilder(plan, style, folder, RoomLookBuilder.RoomLayer).Build("Baked Room");
            RoomBaker.Bake(plan, style, room.transform, $"{folder}/Lighting.lighting");
            var furniture = AssetDatabase.LoadAssetAtPath<FurnitureModelCatalog>(RoomLookBuilder.FurnitureModelsPathOf(style));
            var look = RoomLookSaver.Save(style, room, furniture, $"{folder}/{style.Name}", false);
            LookThumbnail.Save(layout, room, look, RoomLookBuilder.FindFurnitureLight(), $"{folder}/{style.Name}");
            return look;
        }

        private static BakedRoom SavePrefab(BakedRoom room, string path)
        {
            // 絵を写すときに縮めた壁のまま残さない
            foreach (Transform part in room.transform) part.localScale = Vector3.one;
            foreach (Transform part in room.transform) part.gameObject.SetActive(true);
            return PrefabUtility.SaveAsPrefabAsset(room.gameObject, path).GetComponent<BakedRoom>();
        }

        private static void SaveStage(string roomId, BakedRoom above, BakedRoom eyeLevel, IReadOnlyList<RoomLook> looks)
        {
            var stage = LookAssets.Save(ScriptableObject.CreateInstance<RoomStage>(), $"{ResourceFolder}/{RoomStage.ResourceNameOf(roomId)}.asset");
            var serialized = new SerializedObject(stage);
            serialized.FindProperty("aboveRoom").objectReferenceValue = above;
            serialized.FindProperty("eyeLevelRoom").objectReferenceValue = eyeLevel;
            serialized.FillArray("looks", looks, (entry, look) => entry.objectReferenceValue = look);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
