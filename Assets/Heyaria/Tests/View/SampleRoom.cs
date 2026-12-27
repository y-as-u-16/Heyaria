using Heyaria.Rules;
using UnityEditor;
using UnityEngine;

namespace Heyaria.View.Tests
{
    /// <summary>アプリに入っている部屋。</summary>
    internal static class SampleRoom
    {
        public static RoomLayout Layout
        {
            get
            {
                var isLoaded = RoomLoading.TryLoad(TextAt("Assets/Heyaria/Data/furniture.json"), TextAt("Assets/Heyaria/Data/Rooms/1ldk-a.json"), out var layout, out var error);
                return isLoaded ? layout : throw new System.InvalidOperationException(error);
            }
        }

        private static string TextAt(string path) => AssetDatabase.LoadAssetAtPath<TextAsset>(path).text;
    }
}
