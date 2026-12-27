using Heyaria.Rules;
using UnityEditor;
using UnityEngine;

namespace Heyaria.View.Tests
{
    /// <summary>アプリに入っている部屋と家具のデータ。</summary>
    internal static class SampleRoom
    {
        private const string FurniturePath = "Assets/Heyaria/Data/furniture.json";

        public static FurnitureCatalog Catalog => RoomDataLoader.LoadCatalog(TextAt(FurniturePath));

        public static RoomLayout Layout
        {
            get
            {
                var isLoaded = RoomLoading.TryLoad(TextAt(FurniturePath), TextAt("Assets/Heyaria/Data/Rooms/1ldk-a.json"), out _, out var layout, out var error);
                return isLoaded ? layout : throw new System.InvalidOperationException(error);
            }
        }

        private static string TextAt(string path) => AssetDatabase.LoadAssetAtPath<TextAsset>(path).text;
    }
}
