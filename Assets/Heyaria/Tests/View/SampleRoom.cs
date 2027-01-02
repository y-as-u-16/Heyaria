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

        /// <summary>シーンに置いた間取りを上から見るときの、雰囲気ごとの見た目。</summary>
        public static IReadOnlyList<RoomLook> Looks
        {
            get
            {
                var all = AllLooks;
                return all.Where(look => all.All(other => other.EyeLevel != look)).ToList();
            }
        }

        private static IReadOnlyList<RoomLook> AllLooks => AssetDatabase.FindAssets("t:RoomLook", new[] { "Assets/Heyaria/Look/Rooms/1ldk-a" }).Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<RoomLook>).ToList();

        public static RoomLayout Layout => Load("1ldk-a");

        /// <summary>2 つ目の間取りの、最初の配置。</summary>
        public static RoomLayout LayoutB => Load("1ldk-b");

        private static RoomLayout Load(string roomId)
        {
            var isLoaded = RoomLoading.TryLoad(TextAt(FurniturePath), TextAt($"Assets/Heyaria/Data/Rooms/{roomId}.json"), out _, out var layout, out var error);
            return isLoaded ? layout : throw new System.InvalidOperationException(error);
        }

        /// <summary>ハルさん、ソウタさん、ミオさん、アオイさん、ゲンさんと、つづきの手紙のミオさん、ソウタさん、ハルさんと、2 人で暮らす 2 組の順。</summary>
        public static IReadOnlyList<ResidentRequest> Requests { get; } = new[] { "haru", "sota", "mio", "aoi", "gen", "mio-2", "sota-2", "haru-2", "kaho-riku", "tome-mao" }
            .Select(id => RequestLoader.Load(TextAt($"Assets/Heyaria/Data/Requests/{id}.json"), new[] { Layout.Room, LayoutB.Room }, Catalog)).ToList();

        /// <summary>ハルさんに引き渡せる配置。植物が無いので、できればの希望だけが残っている。</summary>
        public static RoomLayout ReadyForHaru => Replace(Layout,
            ("bed-1", 11, 4, Rotation.Deg270), ("sofa-1", 7, 9, Rotation.Deg180), ("table-1", 4, 1, Rotation.Deg0), ("fridge-1", 2, 2, Rotation.Deg180));

        private static RoomLayout Replace(RoomLayout layout, params (string Id, int X, int Y, Rotation Rotation)[] spots)
        {
            var placements = spots.Select(spot => new PlacedFurniture(spot.Id, layout.Get(spot.Id).Furniture, new GridPoint(spot.X, spot.Y), spot.Rotation));
            return new RoomLayout(layout.Room, placements);
        }

        private static string TextAt(string path) => AssetDatabase.LoadAssetAtPath<TextAsset>(path).text;
    }
}
