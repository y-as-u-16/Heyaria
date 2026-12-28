using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEditor;
using UnityEngine;

namespace Heyaria.View.Tests
{
    /// <summary>アプリに入っている部屋と家具のデータ。</summary>
    internal static class SampleRoom
    {
        private const string FurniturePath = "Assets/Heyaria/Data/furniture.json";

        public static FurnitureCatalog Catalog { get; } = RoomDataLoader.LoadCatalog(TextAt(FurniturePath));

        /// <summary>北欧風、ホテル風、クラシックの順。</summary>
        public static IReadOnlyList<RoomStyle> Styles { get; } = new[] { "nordic", "hotel", "classic" }
            .Select(id => RoomDataLoader.LoadStyle(TextAt($"Assets/Heyaria/Data/Styles/{id}.json"), Catalog)).ToList();

        /// <summary>上から見るときの、作ってあるすべての見た目。</summary>
        public static IReadOnlyList<RoomLook> Looks
        {
            get
            {
                var all = AllLooks;
                return all.Where(look => all.All(other => other.EyeLevel != look)).ToList();
            }
        }

        private static IReadOnlyList<RoomLook> AllLooks => AssetDatabase.FindAssets("t:RoomLook").Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<RoomLook>).ToList();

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
