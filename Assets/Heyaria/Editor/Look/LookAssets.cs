using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heyaria.Editor
{
    /// <summary>見た目のアセットの置き場所と、作り直し方。</summary>
    internal static class LookAssets
    {
        public const string Root = "Assets/Heyaria/Look";
        public const string ContactShadowPath = Root + "/Materials/Contact Shadow.mat";

        private const int LargeTexture = 1024;
        private const int SmallTexture = 512;

        /// <summary>同じ場所にあれば中身だけ差し替える。消して作ると GUID が変わり、参照がすべて切れる。</summary>
        public static T Save<T>(T asset, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                CreateFolderOf(path);
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }

            asset.name = existing.name;
            EditorUtility.CopySerialized(asset, existing);
            Object.DestroyImmediate(asset);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        public static void CreateFolderOf(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.Refresh();
        }

        public static Material Load(LookStyle style, LookMaterial material) => AssetDatabase.LoadAssetAtPath<Material>(PathOf(style, material.Name));

        /// <summary>光を受けない、単色のマテリアル。</summary>
        public static Material SaveUnlit(LookStyle style, string name, Color color) => SaveUnlit(PathOf(style, name), name, color);

        public static string PathOf(LookStyle style, string materialName) => $"{style.Folder}/Materials/{materialName}.mat";

        public static void ImportTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { $"{Root}/Textures" })) ImportTexture(AssetDatabase.GUIDToAssetPath(guid));
        }

        public static void CreateMaterials(LookStyle style)
        {
            foreach (var material in style.Materials) Save(Create(material), PathOf(style, material.Name));
        }

        /// <summary>どの雰囲気でも同じ、単色のマテリアル。</summary>
        public static Material SaveUnlit(string name, Color color) => SaveUnlit($"{Root}/Materials/{name}.mat", name, color);

        private static Material SaveUnlit(string path, string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name, color = color };
            if (color.a < 1f)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
            }

            return Save(material, path);
        }

        private static Material Create(LookMaterial look)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = look.Name, color = look.Tint };
            material.SetFloat("_Smoothness", look.Smoothness);
            material.SetFloat("_Metallic", look.Metallic);
            var texture = look.Pattern.Texture;
            if (texture == null) return material;

            material.mainTexture = LoadTexture($"{texture}_diff");
            material.SetTexture("_BumpMap", LoadTexture($"{texture}_nor_gl"));
            material.EnableKeyword("_NORMALMAP");
            return material;
        }

        private static Texture2D LoadTexture(string name)
        {
            var path = $"{Root}/Textures/{name}.jpg";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return texture != null ? texture : throw new FileNotFoundException("テクスチャがありません", path);
        }

        private static void ImportTexture(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var isSky = path.EndsWith(".exr");
            var isNormal = path.Contains("_nor_");
            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !isNormal;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = path.Contains("floor") && !isNormal ? LargeTexture : SmallTexture;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "iOS",
                overridden = true,
                maxTextureSize = importer.maxTextureSize,
                format = isSky ? TextureImporterFormat.ASTC_HDR_6x6 : isNormal ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6,
            });
            importer.SaveAndReimport();
        }
    }
}
