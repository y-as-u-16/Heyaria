using System.Collections.Generic;
using System.IO;
using System.Linq;
using Heyaria.Rules;
using Heyaria.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Heyaria.Editor
{
    /// <summary>
    /// 部屋の JSON と家具の形から、マテリアル・メッシュ・プレハブを作り、シーンに置いて光を焼き込む。
    /// 間取り・家具の形・色を変えたら、メニューの Heyaria > 部屋の見た目を作り直す を実行する。
    /// </summary>
    public static class RoomLookBuilder
    {
        internal const string ScenePath = "Assets/Scenes/Room.unity";
        private const string RoomPath = "Assets/Heyaria/Data/Rooms/1ldk-a.json";
        internal const string FurniturePath = "Assets/Heyaria/Data/furniture.json";
        private const string RoomFolder = LookAssets.Root + "/Rooms/1ldk-a";
        private const string RootName = "Baked Room";
        private const string LightName = "Furniture Light";

        // 家具だけを照らす光が、焼き込んだ床と壁を二重に照らさないように分ける
        internal const uint RoomLayer = 1u << 0;
        internal const uint FurnitureLayer = 1u << 1;

        [MenuItem("Heyaria/部屋の見た目を作り直す")]
        public static void Rebuild()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var catalog = RoomDataLoader.LoadCatalog(LoadText(FurniturePath).text);
            var layout = RoomDataLoader.LoadRoom(LoadText(RoomPath).text, catalog);
            var plan = new RoomPlan(layout.Room);
            var styles = LookStyle.All();
            var roomStyles = styles.Select(style => LoadStyle(style, catalog)).ToList();
            LookAssets.ImportTextures();
            LookAssets.Save(new Material(Shader.Find("Heyaria/Contact Shadow")), LookAssets.ContactShadowPath);
            var scene = EditorSceneManager.OpenScene(ScenePath);
            // 最後に焼き込んだものがシーンに残るので、最初に見せる雰囲気（一覧の先頭）を最後にする
            var looks = styles.Reverse().Select(style => Bake(scene, plan, style, isLast: style == styles[0])).Reverse().ToList();
            Connect(styles, looks);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            for (var i = 0; i < styles.Count; i++) SaveThumbnail(layout.WithStyle(roomStyles[i]), looks[i], FolderOf(styles[i]));
            AssetDatabase.SaveAssets();
            // 絵を写すために着せ替えたシーンは、保存せずに開き直す
            EyeLevelBuilder.Build(ScenePath, plan, RoomFolder, RoomLayer, FurnitureLayer);
        }

        /// <summary>部屋の光はそのままにして、家具の形と質感だけを作り直す。</summary>
        [MenuItem("Heyaria/家具だけを作り直す")]
        public static void RebuildFurniture()
        {
            foreach (var style in LookStyle.All())
            {
                LookAssets.CreateMaterials(style, style.Furniture.SelectMany(recipe => recipe.Materials).Distinct());
                SaveFurniture(style);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>上から見る部屋はそのままにして、人の目線で見る部屋だけを作り直す。</summary>
        [MenuItem("Heyaria/人の目線の部屋だけを作り直す")]
        public static void RebuildEyeLevel()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var layout = RoomDataLoader.LoadRoom(LoadText(RoomPath).text, RoomDataLoader.LoadCatalog(LoadText(FurniturePath).text));
            EyeLevelBuilder.Build(ScenePath, new RoomPlan(layout.Room), RoomFolder, RoomLayer, FurnitureLayer);
        }

        /// <summary>書き間違いを、時間のかかる焼き込みの前に見つける。</summary>
        internal static RoomStyle LoadStyle(LookStyle style, FurnitureCatalog catalog)
        {
            var loaded = RoomDataLoader.LoadStyle(LoadText(style.DataPath).text, catalog);
            return loaded.Id == style.Id ? loaded : throw new InvalidDataException($"{style.DataPath} の id を {style.Id} にしてください（今は {loaded.Id}）");
        }

        private static RoomLook Bake(Scene scene, RoomPlan plan, LookStyle style, bool isLast)
        {
            foreach (var old in scene.GetRootGameObjects().Where(root => root.name == RootName || root.name == LightName))
            {
                Object.DestroyImmediate(old);
            }

            LookAssets.CreateMaterials(style);
            var furniture = SaveFurniture(style);
            var bakedRoom = new RoomSceneBuilder(plan, style, RoomFolder, RoomLayer).Build(RootName);
            var light = CreateFurnitureLight();
            RoomBaker.Bake(plan, style, bakedRoom.transform, $"{RoomFolder}/Lighting.lighting");
            var look = RoomLookSaver.Save(style, bakedRoom, furniture, FolderOf(style), isLast);
            look.LightUp(light, Camera.main);
            return look;
        }

        private static void SaveThumbnail(RoomLayout layout, RoomLook look, string folder)
        {
            LookThumbnail.Save(layout, Object.FindAnyObjectByType<BakedRoom>(), look, FindFurnitureLight(), folder);
        }

        private static string FolderOf(LookStyle style) => $"{RoomFolder}/{style.Name}";

        internal static TextAsset LoadText(string path)
        {
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            return text != null ? text : throw new FileNotFoundException("データのファイルがありません", path);
        }

        internal static Light FindFurnitureLight() => GameObject.Find(LightName).GetComponent<Light>();

        internal static string FurnitureModelsPathOf(LookStyle style) => $"{style.Folder}/Furniture/FurnitureModels.asset";

        private static FurnitureModelCatalog SaveFurniture(LookStyle style)
        {
            var prefabs = style.Furniture.Select(recipe => (recipe.FurnitureId, Model: SavePrefab(style, recipe))).ToList();
            var catalog = LookAssets.Save(ScriptableObject.CreateInstance<FurnitureModelCatalog>(), FurnitureModelsPathOf(style));
            var serialized = new SerializedObject(catalog);
            serialized.FillArray("entries", prefabs, (entry, prefab) =>
            {
                entry.FindPropertyRelative("furnitureId").stringValue = prefab.FurnitureId;
                entry.FindPropertyRelative("model").objectReferenceValue = prefab.Model;
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        private static FurnitureModel SavePrefab(LookStyle style, FurnitureRecipe recipe)
        {
            var folder = $"{style.Folder}/Furniture";
            var mesh = LookAssets.Save(recipe.ToMesh(), $"{folder}/{recipe.FurnitureId}.asset");
            var root = new GameObject(recipe.FurnitureId, typeof(MeshFilter), typeof(MeshRenderer), typeof(FurnitureModel));
            root.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = recipe.Materials.Select(material => LookAssets.Load(style, material)).ToArray();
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

        private static Light CreateFurnitureLight()
        {
            var light = new GameObject(LightName, typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            // 床と壁はこの光を受けないので影が出ない。足元の影は影の板で描く
            light.shadows = LightShadows.None;
            light.GetUniversalAdditionalLightData().renderingLayers = FurnitureLayer;
            return light;
        }

        private static void Connect(IReadOnlyList<LookStyle> styles, IReadOnlyList<RoomLook> looks)
        {
            var screen = new SerializedObject(Object.FindAnyObjectByType<RoomScreen>());
            screen.FillArray("styleData", styles, (entry, style) => entry.objectReferenceValue = LoadText(style.DataPath));
            screen.FillArray("looks", looks, (entry, look) => entry.objectReferenceValue = look);
            screen.FindProperty("bakedRoom").objectReferenceValue = Object.FindAnyObjectByType<BakedRoom>();
            screen.FindProperty("furnitureLight").objectReferenceValue = FindFurnitureLight();
            screen.FindProperty("shadowMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(LookAssets.ContactShadowPath);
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
