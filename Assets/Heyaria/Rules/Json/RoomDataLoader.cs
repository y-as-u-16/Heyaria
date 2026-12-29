using System;
using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>部屋と家具を JSON から読む。</summary>
    public static class RoomDataLoader
    {
        private static readonly int[] RotationDegrees = Enum.GetValues(typeof(Rotation)).Cast<int>().ToArray();

        /// <exception cref="RoomDataException">JSON が壊れているか、値がおかしい。</exception>
        public static FurnitureCatalog LoadCatalog(string json)
        {
            var root = JsonObjectReader.Parse(json);
            root.RejectUnknown("colors", "furniture");
            var colorList = root.OptionalObjects("colors").Select(ReadColor).ToList();
            var colors = root.Build(() => UniqueIds.ToDictionary(colorList, color => color.Id, "colors"));
            var furniture = root.Objects("furniture").Select(item => ReadFurniture(item, colors)).ToList();
            return root.Build(() => new FurnitureCatalog(furniture));
        }

        /// <exception cref="RoomDataException">JSON が壊れているか、値がおかしい。</exception>
        public static RoomStyle LoadStyle(string json, FurnitureCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            var root = JsonObjectReader.Parse(json);
            root.RejectUnknown("id", "name", "theme", "colors");
            var theme = ReadTheme(root.Object("theme"));
            var colors = root.OptionalObjects("colors").Select(item => ReadStyleColor(item, catalog)).ToList();
            var colorByFurniture = root.Build(() => UniqueIds.ToDictionary(colors, color => color.FurnitureId, "colors", "furniture"));
            return new RoomStyle(root.Text("id"), root.Text("name"), theme, colorByFurniture.ToDictionary(pair => pair.Key, pair => pair.Value.Color));
        }

        /// <summary>部屋と、最初に置いてある家具を読む。家具が重なっていてもエラーにはしない。</summary>
        /// <exception cref="RoomDataException">JSON が壊れているか、値がおかしい。</exception>
        public static RoomLayout LoadRoom(string json, FurnitureCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            var root = JsonObjectReader.Parse(json);
            root.RejectUnknown("id", "name", "passageWidth", "map", "entrance", "goals", "placements");
            var room = ReadRoom(root);
            var placements = root.Objects("placements").Select(item => ReadPlacement(item, catalog)).ToList();
            return root.Build(() => new RoomLayout(room, placements));
        }

        private static Furniture ReadFurniture(JsonObjectReader item, IReadOnlyDictionary<string, FurnitureColor> colorsById)
        {
            item.RejectUnknown("id", "name", "width", "depth", "tall", "flat", "walkable", "soft", "limit", "colors");
            var id = item.Text("id");
            var name = item.Text("name");
            var width = item.Integer("width");
            var depth = item.Integer("depth");
            var isTall = item.Flag("tall");
            var isFlat = item.Flag("flat");
            var isWalkable = item.Flag("walkable");
            var isSoft = item.Flag("soft");
            var limit = item.OptionalInteger("limit");
            var colors = item.OptionalRows("colors").Select(color => FindColor(item, color, colorsById)).ToList();
            return item.Build(() => new Furniture(id, name, width, depth, isTall, isFlat, isWalkable, limit, colors, isSoft));
        }

        private static FurnitureColor ReadColor(JsonObjectReader item)
        {
            item.RejectUnknown("id", "name", "hex");
            var id = item.Text("id");
            var name = item.Text("name");
            var hex = item.Text("hex");
            return item.Build(() => new FurnitureColor(id, name, hex));
        }

        private static FurnitureColor FindColor(JsonObjectReader item, string id, IReadOnlyDictionary<string, FurnitureColor> colorsById)
        {
            return colorsById.TryGetValue(id, out var color) ? color : throw item.Error("colors", $"知らない色 ID \"{id}\" です");
        }

        private static Theme ReadTheme(JsonObjectReader item)
        {
            item.RejectUnknown("id", "name");
            return new Theme(item.Text("id"), item.Text("name"));
        }

        private static (string FurnitureId, FurnitureColor Color) ReadStyleColor(JsonObjectReader item, FurnitureCatalog catalog)
        {
            item.RejectUnknown("furniture", "color");
            var furniture = FindFurniture(item, catalog);
            var colorId = item.Text("color");
            var color = furniture.Colors.FirstOrDefault(choice => choice.Id == colorId);
            return color != null ? (furniture.Id, color) : throw item.Error("color", $"家具 \"{furniture.Id}\" に色 \"{colorId}\" はありません");
        }

        private static Furniture FindFurniture(JsonObjectReader item, FurnitureCatalog catalog)
        {
            var id = item.Text("furniture");
            return catalog.TryGet(id, out var furniture) ? furniture : throw item.Error("furniture", $"知らない家具 ID \"{id}\" です");
        }

        private static Room ReadRoom(JsonObjectReader root)
        {
            var id = root.Text("id");
            var name = root.Text("name");
            var rows = root.Rows("map");
            var map = root.Build(() => new RoomMap(rows));
            var passageWidth = root.Integer("passageWidth");
            var entrance = ReadPoint(root.Object("entrance"));
            var goals = root.Objects("goals").Select(ReadGoal).ToList();
            return root.Build(() => new Room(id, name, map, passageWidth, entrance, goals));
        }

        private static PassageGoal ReadGoal(JsonObjectReader item)
        {
            item.RejectUnknown("id", "name", "cells");
            var id = item.Text("id");
            var name = item.Text("name");
            var cells = item.Objects("cells").Select(ReadPoint).ToList();
            return item.Build(() => new PassageGoal(id, name, cells));
        }

        private static PlacedFurniture ReadPlacement(JsonObjectReader item, FurnitureCatalog catalog)
        {
            item.RejectUnknown("id", "furniture", "x", "y", "rotation");
            var furniture = FindFurniture(item, catalog);
            return new PlacedFurniture(item.Text("id"), furniture, new GridPoint(item.Integer("x"), item.Integer("y")), ReadRotation(item));
        }

        internal static Rotation ReadRotation(JsonObjectReader item)
        {
            var degrees = item.Integer("rotation");
            if (!RotationDegrees.Contains(degrees))
            {
                throw item.Error("rotation", $"{string.Join("、", RotationDegrees)} のどれかにしてください（今の値: {degrees}）");
            }

            return (Rotation)degrees;
        }

        private static GridPoint ReadPoint(JsonObjectReader item)
        {
            item.RejectUnknown("x", "y");
            return new GridPoint(item.Integer("x"), item.Integer("y"));
        }
    }
}
