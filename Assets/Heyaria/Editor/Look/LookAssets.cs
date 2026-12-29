using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        private const float GradientPower = 2.2f;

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
            // 空にせずに写すと描画側に前の形が残り、続けて撮る小さな絵が古い形で写る
            if (existing is Mesh mesh) mesh.Clear();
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

        public static void CreateMaterials(LookStyle style) => CreateMaterials(style, style.Materials);

        public static void CreateMaterials(LookStyle style, IEnumerable<LookMaterial> materials)
        {
            foreach (var material in materials) Save(Create(material), PathOf(style, material.Name));
        }

        /// <summary>光を受けない、絵を貼ったマテリアル。</summary>
        public static Material SavePicture(LookStyle style, string name, string picture, Color tint)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name, color = tint, mainTexture = LoadTexture(picture) };
            return Save(material, PathOf(style, name));
        }

        /// <summary>光を受けない、模様の縦の位置で色が変わるマテリアル。</summary>
        /// <param name="style">雰囲気。</param>
        /// <param name="name">マテリアルの名前。色の並びの画像も同じ名前で保存する。</param>
        /// <param name="from">縦の位置が 0 の色。</param>
        /// <param name="to">縦の位置が 1 の色。1 に近い所で急に近づける。</param>
        public static Material SaveGradient(LookStyle style, string name, Color from, Color to)
        {
            const int width = 4, steps = 64;
            var texture = new Texture2D(width, steps, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(Enumerable.Range(0, width * steps).Select(i => Color.Lerp(from, to, Mathf.Pow((i / width) / (steps - 1f), GradientPower))).ToArray());
            texture.Apply();
            var saved = Save(texture, $"{style.Folder}/Materials/{name} Gradient.asset");
            return Save(new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name, mainTexture = saved }, PathOf(style, name));
        }

        public static Material SaveRoomShadow() => Save(new Material(Shader.Find("Heyaria/Room Shadow")), $"{Root}/Materials/Room Shadow.mat");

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
            if (look.Glow > 0f)
            {
                material.SetColor("_EmissionColor", look.Color * look.Glow);
                material.EnableKeyword("_EMISSION");
                // URP はこの印を見て、保存のときに光の有無を決め直す
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            }

            var texture = look.Pattern.Texture;
            if (texture == null) return material;

            material.mainTexture = LoadTexture($"{texture}_diff");
            material.SetTexture("_BumpMap", LoadTexture($"{texture}_nor_gl"));
            material.EnableKeyword("_NORMALMAP");
            return material;
        }

        /// <summary>既製の家具の形の、名前を付けた部分。</summary>
        public static Mesh LoadModel(string name, string part)
        {
            var path = $"{Root}/Models/{name}.obj";
            var mesh = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault(item => item.name == part);
            return mesh != null ? mesh : throw new FileNotFoundException($"既製の家具の形に {part} がありません", path);
        }

        /// <summary>環境光の画像。</summary>
        public static Texture2D LoadSky(string name) => LoadTexture(name, "exr");

        private static Texture2D LoadTexture(string name, string extension = "jpg")
        {
            var path = $"{Root}/Textures/{name}.{extension}";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return texture != null ? texture : throw new FileNotFoundException("テクスチャがありません", path);
        }

        /// <summary>織り目は、色よりも凹凸で見える。</summary>
        private static bool IsWoven(string path) => path.Contains("_linen_");

        private static bool IsSeenClose(string path) => path.Contains("floor") || path.Contains("parquet") || path.Contains("_table_");

        private static void ImportTexture(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var isSky = path.EndsWith(".exr");
            var isNormal = path.Contains("_nor_");
            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !isNormal;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = (isNormal ? IsWoven(path) : IsSeenClose(path)) ? LargeTexture : SmallTexture;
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
