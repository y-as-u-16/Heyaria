using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using Heyaria.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Heyaria.Editor
{
    /// <summary>
    /// 部屋の JSON と家具の形から、マテリアル・メッシュ・プレハブを作り、シーンに置いて光を焼き込む。
    /// 間取り・家具の形・色を変えたら、メニューの Heyaria > 部屋の見た目を作り直す を実行する。
    /// </summary>
    public static class RoomLookBuilder
    {
        private const string ScenePath = "Assets/Scenes/Room.unity";
        private const string RoomPath = "Assets/Heyaria/Data/Rooms/1ldk-a.json";
        private const string FurniturePath = "Assets/Heyaria/Data/furniture.json";
        private const string RoomFolder = LookAssets.Root + "/Rooms/1ldk-a";
        private const string RootName = "Baked Room";
        private const string LightName = "Furniture Light";

        // 家具だけを照らす光が、焼き込んだ床と壁を二重に照らさないように分ける
        private const uint RoomLayer = 1u << 0;
        private const uint FurnitureLayer = 1u << 1;

        [MenuItem("Heyaria/部屋の見た目を作り直す")]
        public static void Rebuild()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var plan = new RoomPlan(LoadRoom());
            LookAssets.CreateMaterials();
            var catalog = SaveFurniture();
            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var old in scene.GetRootGameObjects().Where(root => root.name == RootName || root.name == LightName || root.name == "Directional Light"))
            {
                Object.DestroyImmediate(old);
            }

            var bakedRoom = new RoomSceneBuilder(plan, RoomFolder, RoomLayer).Build(RootName);
            CreateFurnitureLight();
            RoomBaker.Bake(plan, bakedRoom.transform, $"{RoomFolder}/Lighting.lighting");
            Connect(catalog, bakedRoom);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static Room LoadRoom()
        {
            var catalog = RoomDataLoader.LoadCatalog(AssetDatabase.LoadAssetAtPath<TextAsset>(FurniturePath).text);
            return RoomDataLoader.LoadRoom(AssetDatabase.LoadAssetAtPath<TextAsset>(RoomPath).text, catalog).Room;
        }

        private static FurnitureModelCatalog SaveFurniture()
        {
            var prefabs = FurnitureRecipe.All.Select(recipe => (recipe.FurnitureId, Model: SavePrefab(recipe))).ToList();
            var catalog = LookAssets.Save(ScriptableObject.CreateInstance<FurnitureModelCatalog>(), $"{LookAssets.Root}/Furniture/FurnitureModels.asset");
            var serialized = new SerializedObject(catalog);
            serialized.FillArray("entries", prefabs, (entry, prefab) =>
            {
                entry.FindPropertyRelative("furnitureId").stringValue = prefab.FurnitureId;
                entry.FindPropertyRelative("model").objectReferenceValue = prefab.Model;
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        private static FurnitureModel SavePrefab(FurnitureRecipe recipe)
        {
            var folder = $"{LookAssets.Root}/Furniture";
            var mesh = LookAssets.Save(recipe.ToMesh(), $"{folder}/{recipe.FurnitureId}.asset");
            var root = new GameObject(recipe.FurnitureId, typeof(MeshFilter), typeof(MeshRenderer), typeof(FurnitureModel));
            root.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = recipe.Materials.Select(LookAssets.Load).ToArray();
            renderer.renderingLayerMask = RoomLayer | FurnitureLayer;
            var model = new SerializedObject(root.GetComponent<FurnitureModel>());
            model.FindProperty("body").objectReferenceValue = renderer;
            model.FindProperty("shadowStrength").floatValue = recipe.ShadowStrength;
            model.FindProperty("patternAverage").colorValue = recipe.Materials[0].Pattern.Average;
            model.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{folder}/{recipe.FurnitureId}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<FurnitureModel>();
        }

        private static void CreateFurnitureLight()
        {
            var light = new GameObject(LightName, typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            light.transform.rotation = RoomBaker.SunRotation;
            light.color = RoomBaker.SunColor;
            light.intensity = 0.55f;
            // 床と壁はこの光を受けないので影が出ない。足元の影は影の板で描く
            light.shadows = LightShadows.None;
            light.GetUniversalAdditionalLightData().renderingLayers = FurnitureLayer;
        }

        private static void Connect(FurnitureModelCatalog catalog, BakedRoom bakedRoom)
        {
            var screen = new SerializedObject(Object.FindAnyObjectByType<RoomScreen>());
            screen.FindProperty("furnitureModels").objectReferenceValue = catalog;
            screen.FindProperty("bakedRoom").objectReferenceValue = bakedRoom;
            screen.FindProperty("shadowMaterial").objectReferenceValue = LookAssets.Save(
                new Material(Shader.Find("Heyaria/Contact Shadow")), $"{LookAssets.Root}/Materials/Contact Shadow.mat");
            screen.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    internal static class SerializedObjectExtensions
    {
        public static void FillArray<T>(this SerializedObject target, string property, IReadOnlyList<T> values, System.Action<SerializedProperty, T> fill)
        {
            var array = target.FindProperty(property);
            array.arraySize = values.Count;
            for (var i = 0; i < values.Count; i++) fill(array.GetArrayElementAtIndex(i), values[i]);
        }
    }
}
