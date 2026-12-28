using System.IO;
using System.Linq;
using Heyaria.View;
using UnityEditor;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>焼き込んだばかりのシーンから、材質と光を <see cref="RoomLook"/> に写し取る。</summary>
    internal static class RoomLookSaver
    {
        /// <param name="style">いま焼き込んである雰囲気。</param>
        /// <param name="room">シーンに置いた部屋。</param>
        /// <param name="furniture">雰囲気の家具。</param>
        /// <param name="folder">この部屋と雰囲気の置き場所。</param>
        /// <param name="staysInScene">最後に焼き込み、シーンに残す雰囲気か。画像は写さずに、シーンのものを使う。</param>
        /// <param name="reflection">使い回す映り込みの画像。省くと、いま焼き込んだものを使う。</param>
        public static RoomLook Save(LookStyle style, BakedRoom room, FurnitureModelCatalog furniture, string folder, bool staysInScene, Texture reflection = null)
        {
            Texture Keep(Texture baked) => staysInScene ? baked : CopyTexture(baked, folder);

            var lightmaps = LightmapSettings.lightmaps.Select(map => Keep(map.lightmapColor)).ToList();
            var probes = LookAssets.Save(Object.Instantiate(LightmapSettings.lightProbes), $"{folder}/Light Probes.asset");
            var look = LookAssets.Save(ScriptableObject.CreateInstance<RoomLook>(), $"{folder}/Look.asset");
            var serialized = new SerializedObject(look);
            serialized.FindProperty("styleId").stringValue = style.Id;
            serialized.FindProperty("furniture").objectReferenceValue = furniture;
            serialized.FindProperty("background").colorValue = style.Finish.Background;
            serialized.FindProperty("lightRotation").quaternionValue = style.Light.SunRotation;
            serialized.FindProperty("lightColor").colorValue = style.Light.FurnitureColor;
            serialized.FindProperty("lightIntensity").floatValue = style.Light.FurnitureIntensity;
            serialized.FindProperty("lightProbes").objectReferenceValue = probes;
            serialized.FindProperty("reflection").objectReferenceValue = reflection != null ? reflection : Keep(BakedReflection());
            serialized.FillArray("lightmaps", lightmaps, (entry, texture) => entry.objectReferenceValue = texture);
            serialized.FillArray("surfaces", room.Surfaces, (entry, renderer) =>
            {
                entry.FindPropertyRelative("material").objectReferenceValue = renderer.sharedMaterial;
                entry.FindPropertyRelative("lightmapIndex").intValue = renderer.lightmapIndex;
                entry.FindPropertyRelative("lightmapScaleOffset").vector4Value = renderer.lightmapScaleOffset;
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return look;
        }

        /// <summary>焼き込みがシーンと同じ名前のフォルダに書き出した、環境の映り込み。</summary>
        private static Texture BakedReflection()
        {
            var folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(Lightmapping.lightingDataAsset));
            var path = $"{folder}/ReflectionProbe-0.exr";
            var reflection = AssetDatabase.LoadAssetAtPath<Texture>(path);
            return reflection != null ? reflection : throw new FileNotFoundException("映り込みの画像がありません", path);
        }

        private static Texture CopyTexture(Texture baked, string folder)
        {
            var source = AssetDatabase.GetAssetPath(baked);
            var target = $"{folder}/{Path.GetFileName(source)}";
            LookAssets.CreateFolderOf(target);
            if (File.Exists(target))
            {
                // 作り直しても GUID を変えないように、中身だけを入れ替える
                File.Copy(source, target, true);
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
            }
            else if (!AssetDatabase.CopyAsset(source, target))
            {
                throw new IOException($"{source} を写せませんでした");
            }

            return AssetDatabase.LoadAssetAtPath<Texture>(target);
        }
    }
}
