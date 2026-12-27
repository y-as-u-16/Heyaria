using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View.Tests
{
    internal static class ViewTestRooms
    {
        public static readonly Vector2 Portrait = new Vector2(1206f, 2622f);
        public static readonly Vector2 Landscape = new Vector2(2622f, 1206f);

        public static readonly Furniture Box = new Furniture("box", "箱", 1, 1);
        public static readonly Furniture Sofa = new Furniture("sofa", "ソファ", 3, 1);
        public static readonly Furniture Rug = new Furniture("rug", "ラグ", 3, 2, isFlat: true, isWalkable: true);

        /// <summary>床が 6 x 5 マスの部屋。入口は左上、窓は右下。</summary>
        public static RoomLayout Layout(params PlacedFurniture[] placements)
        {
            return Layout(new[] { "########", "#......#", "#......#", "#......#", "#......#", "#......#", "########" }, new GridPoint(6, 5), placements);
        }

        public static RoomLayout Layout(string[] rows, GridPoint goal, params PlacedFurniture[] placements)
        {
            var goals = new[] { new PassageGoal("window", "窓", new[] { goal }) };
            return new RoomLayout(new Room("test", "テスト", new RoomMap(rows), 1, new GridPoint(1, 1), goals), placements);
        }

        public static PlacedFurniture Place(string id, Furniture furniture, int x, int y, Rotation rotation = Rotation.Deg0)
        {
            return new PlacedFurniture(id, furniture, new GridPoint(x, y), rotation);
        }

        /// <summary>3D 空間の点が、画面のどこに見えるか。</summary>
        public static Vector2 ToScreen(OrbitCamera camera, Vector3 point, Vector2 screen)
        {
            var local = Quaternion.Inverse(camera.Rotation) * (point - camera.Position);
            var slope = Mathf.Tan(OrbitCamera.FieldOfView * Mathf.Deg2Rad / 2f);
            var x = local.x / local.z / (slope * screen.x / screen.y);
            var y = local.y / local.z / slope;
            return new Vector2((x + 1f) / 2f * screen.x, (y + 1f) / 2f * screen.y);
        }
    }
}
