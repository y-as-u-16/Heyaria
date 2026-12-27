using System.Linq;

namespace Heyaria.Rules.Tests
{
    internal static class TestRooms
    {
        public static readonly Furniture Box = new Furniture("box", "箱", 1, 1);
        public static readonly Furniture Bed = new Furniture("bed", "ベッド", 5, 3);
        public static readonly Furniture Sofa = new Furniture("sofa", "ソファ", 3, 1);
        public static readonly Furniture Fridge = new Furniture("fridge", "冷蔵庫", 2, 2, isTall: true);
        public static readonly Furniture Rug = new Furniture("rug", "ラグ", 3, 2, isFlat: true, isWalkable: true);
        public static readonly Furniture Cushion = new Furniture("cushion", "クッション", 1, 1, isWalkable: true);

        /// <summary>入口が左上の床、行き先が右下の床にある、壁で囲まれた部屋。</summary>
        public static Room Walled(int floorWidth, int floorDepth, int passageWidth = 1)
        {
            var edge = new string('#', floorWidth + 2);
            var floor = "#" + new string('.', floorWidth) + "#";
            var rows = new[] { edge }.Concat(Enumerable.Repeat(floor, floorDepth)).Concat(new[] { edge });
            return FromMap(new GridPoint(1, 1), new GridPoint(floorWidth, floorDepth), passageWidth, rows.ToArray());
        }

        public static Room FromMap(GridPoint entrance, GridPoint goal, int passageWidth, params string[] rows)
        {
            var goals = new[] { new PassageGoal("window", "窓", new[] { goal }) };
            return new Room("test", "テスト", new RoomMap(rows), passageWidth, entrance, goals);
        }

        public static PlacedFurniture Place(string id, Furniture furniture, int x, int y, Rotation rotation = Rotation.Deg0)
        {
            return new PlacedFurniture(id, furniture, new GridPoint(x, y), rotation);
        }

        public static RoomLayout Layout(Room room, params PlacedFurniture[] placed)
        {
            return new RoomLayout(room, placed);
        }
    }
}
