using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Heyaria.Rules
{
    /// <summary>飾った部屋を、保存用の JSON にしたり、戻したりする。</summary>
    public static class RoomSave
    {
        /// <summary>前の版を読めなくなる形に変えたら増やす。</summary>
        private const int Version = 1;

        public static string ToJson(RoomLayout layout)
        {
            var root = new JObject
            {
                ["version"] = Version,
                ["room"] = layout.Room.Id,
                ["placements"] = new JArray(layout.Placements.Select(ToJson)),
            };
            if (layout.Style != null) root["style"] = layout.Style.Id;
            return root.ToString(Formatting.None);
        }

        /// <summary>
        /// 保存した配置に戻す。アプリの更新で家具や色が変わっていても、使えるものはできるだけ残す。
        /// 最初からある家具は必ず 1 つずつ置き、使えない小物は飛ばす。
        /// </summary>
        /// <param name="json">保存した JSON。</param>
        /// <param name="initial">部屋の最初の配置。</param>
        /// <param name="catalog">今の家具の一覧。</param>
        /// <param name="styles">今の雰囲気の一覧。保存した雰囲気が無ければ、先頭の雰囲気にする。</param>
        /// <exception cref="RoomDataException">壊れているか、読めない版か、別の部屋のデータ。</exception>
        public static RoomLayout FromJson(string json, RoomLayout initial, FurnitureCatalog catalog, IEnumerable<RoomStyle> styles)
        {
            var root = JsonObjectReader.Parse(json);
            var version = root.Integer("version");
            if (version != Version) throw root.Error("version", $"読めるのは版 {Version} だけです（今の値: {version}）");
            if (root.Text("room") != initial.Room.Id) throw root.Error("room", $"部屋 \"{initial.Room.Id}\" のデータではありません");
            // 雰囲気を選べるようになる前のデータは、色を選んだかを区別せずに書いていた
            var styleId = root.OptionalText("style");
            // 依頼の始まりの雰囲気にはしない。前から飾っていた部屋の見た目が、急に変わるため
            var style = styles.FirstOrDefault(item => item.Id == styleId) ?? styles.FirstOrDefault() ?? initial.Style;

            var saved = root.Objects("placements").Select(item => Read(item, catalog, isColorAlwaysWritten: styleId == null)).Where(item => item != null).ToList();
            var withinLimit = new HashSet<PlacedFurniture>(saved.Where(item => item.Furniture.IsAccessory && IsInside(item, initial.Room.Map))
                .GroupBy(item => item.Furniture)
                .SelectMany(sameKind => sameKind.Take(sameKind.Key.Limit)));
            // 置いた順で赤くなる側が変わるので、種類ごとにまとめ直さない
            var accessories = saved.Where(withinLimit.Contains);
            var fixtures = initial.Placements.Where(item => !item.Furniture.IsAccessory).Select(item => Restore(item, saved, initial.Room.Map));
            return root.Build(() => new RoomLayout(initial.Room, fixtures.Concat(accessories), style));
        }

        private static JObject ToJson(PlacedFurniture item)
        {
            var json = new JObject
            {
                ["id"] = item.Id,
                ["furniture"] = item.Furniture.Id,
                ["x"] = item.Position.X,
                ["y"] = item.Position.Y,
                ["rotation"] = (int)item.Rotation,
            };
            if (item.IsPainted) json["color"] = item.Color.Id;
            return json;
        }

        /// <summary>今の一覧に無い家具なら null を返す。</summary>
        private static PlacedFurniture Read(JsonObjectReader item, FurnitureCatalog catalog, bool isColorAlwaysWritten)
        {
            var id = item.Text("id");
            var position = new GridPoint(item.Integer("x"), item.Integer("y"));
            var rotation = RoomDataLoader.ReadRotation(item);
            var color = item.OptionalText("color");
            if (!catalog.TryGet(item.Text("furniture"), out var furniture)) return null;

            var placed = new PlacedFurniture(id, furniture, position, rotation);
            return isColorAlwaysWritten && color == placed.Color?.Id ? placed : PaintIfPossible(placed, color);
        }

        private static PlacedFurniture Restore(PlacedFurniture initial, IEnumerable<PlacedFurniture> saved, RoomMap map)
        {
            var found = saved.FirstOrDefault(item => item.Id == initial.Id && item.Furniture.Id == initial.Furniture.Id);
            if (found == null) return initial;

            return IsInside(found, map) ? found : PaintIfPossible(initial, found.IsPainted ? found.Color.Id : null);
        }

        private static PlacedFurniture PaintIfPossible(PlacedFurniture item, string colorId)
        {
            return item.Furniture.Colors.Any(color => color.Id == colorId) ? item.Painted(colorId) : item;
        }

        /// <summary>間取りの範囲に収まるか。離れすぎた家具は、画面に映らず、つかんで戻せない。</summary>
        private static bool IsInside(PlacedFurniture item, RoomMap map)
        {
            var cells = item.Footprint;
            return cells.TopLeft.X >= 0 && cells.TopLeft.X <= map.Width - cells.Width
                && cells.TopLeft.Y >= 0 && cells.TopLeft.Y <= map.Depth - cells.Depth;
        }
    }
}
