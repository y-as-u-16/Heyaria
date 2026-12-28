using System.IO;
using System.Linq;
using Heyaria.Rules;
using Heyaria.View;
using UnityEditor;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>雰囲気を選ぶときに見せる小さな絵を、最初の配置の部屋を写して作る。</summary>
    internal static class LookThumbnail
    {
        private const int Samples = 8;
        private const float Pitch = 55f;
        private static readonly Vector2Int Size = new Vector2Int(480, 400);
        private static readonly Rect RoomArea = new Rect(16f, 16f, 448f, 368f);

        /// <param name="layout">写す配置。雰囲気も決めておく。</param>
        /// <param name="room">シーンに置いた部屋。</param>
        /// <param name="look">雰囲気の見た目。</param>
        /// <param name="light">家具を照らす光。</param>
        /// <param name="folder">この部屋と雰囲気の置き場所。</param>
        public static void Save(RoomLayout layout, BakedRoom room, RoomLook look, Light light, string folder)
        {
            var camera = Camera.main;
            var parent = new GameObject("Thumbnail Furniture").transform;
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var shadow = AssetDatabase.LoadAssetAtPath<Material>(LookAssets.ContactShadowPath);
            var rotation = Quaternion.Euler(Pitch, 0f, 0f);
            using var builder = new FurnitureBuilder(look.Furniture, new BlockFactory(cube, shadow), cube, shadow);
            try
            {
                room.Wear(look);
                look.LightUp(light, camera);
                room.Follow(rotation, float.PositiveInfinity);
                new FurnitureViews(layout, builder, parent).Pose(layout);
                camera.fieldOfView = OrbitCamera.FieldOfView;
                var area = PhotoFraming.SlopesOf(RoomArea, Size, OrbitCamera.FieldOfView);
                camera.transform.SetPositionAndRotation(PhotoFraming.PositionFor(room.VisibleParts(), rotation, area), rotation);
                var path = $"{folder}/Thumbnail.png";
                File.WriteAllBytes(path, Photograph(camera));
                Connect(look, Import(path));
            }
            finally
            {
                Object.DestroyImmediate(parent.gameObject);
            }
        }

        private static byte[] Photograph(Camera camera)
        {
            var picture = new RenderTexture(Size.x, Size.y, 24) { antiAliasing = Samples };
            var pixels = new Texture2D(Size.x, Size.y, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = picture;
                // 材質や形を作り直した直後の 1 枚目は、作り直す前の姿や別の材質で写ることがあるので捨てる
                camera.Render();
                camera.Render();
                RenderTexture.active = picture;
                pixels.ReadPixels(new Rect(Vector2.zero, Size), 0, 0);
                return pixels.EncodeToPNG();
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(picture);
                Object.DestroyImmediate(pixels);
            }
        }

        private static Texture2D Import(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void Connect(RoomLook look, Texture2D thumbnail)
        {
            var serialized = new SerializedObject(look);
            serialized.FindProperty("thumbnail").objectReferenceValue = thumbnail;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
