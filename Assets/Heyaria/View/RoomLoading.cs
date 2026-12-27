using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;

namespace Heyaria.View
{
    /// <summary>部屋と雰囲気の JSON を読む。失敗しても例外を外へ出さず、画面に出す文にして返す。</summary>
    public static class RoomLoading
    {
        public static bool TryLoad(string furnitureJson, string roomJson, out FurnitureCatalog catalog, out RoomLayout layout, out string error)
        {
            FurnitureCatalog readCatalog = null;
            RoomLayout readLayout = null;
            var isLoaded = TryRead(() =>
            {
                readCatalog = RoomDataLoader.LoadCatalog(furnitureJson);
                readLayout = RoomDataLoader.LoadRoom(roomJson, readCatalog);
            }, out error, furnitureJson, roomJson);
            catalog = readCatalog;
            layout = readLayout;
            return isLoaded;
        }

        /// <summary>雰囲気を読む。読めないものは飛ばし、1 つでも読めれば true を返す。</summary>
        /// <param name="jsons">雰囲気ごとの JSON。</param>
        /// <param name="catalog">家具の一覧。</param>
        /// <param name="styles">読めた雰囲気。</param>
        /// <param name="error">読めなかった理由。すべて読めれば空。</param>
        public static bool TryLoadStyles(IEnumerable<string> jsons, FurnitureCatalog catalog, out IReadOnlyList<RoomStyle> styles, out string error)
        {
            var loaded = new List<RoomStyle>();
            var errors = new List<string>();
            foreach (var json in jsons)
            {
                if (!TryRead(() => loaded.Add(RoomDataLoader.LoadStyle(json, catalog)), out var reason, json)) errors.Add(reason);
            }

            styles = loaded;
            error = loaded.Count == 0 && errors.Count == 0 ? "雰囲気のデータがありません" : string.Join("\n", errors);
            return loaded.Count > 0;
        }

        // RoomScreen を雰囲気の切り替えに対応させるまでのつなぎ
        public static bool TryLoadTheme(string json, out Theme theme, out string error)
        {
            Theme readTheme = null;
            var isLoaded = TryRead(() => readTheme = RoomDataLoader.LoadStyle(json, new FurnitureCatalog(new Furniture[0])).Theme, out error, json);
            theme = readTheme;
            return isLoaded;
        }

        private static bool TryRead(Action read, out string error, params string[] files)
        {
            error = "";
            if (files.Contains(null))
            {
                error = "データのファイルが見つかりません";
                return false;
            }

            try
            {
                read();
                return true;
            }
            catch (RoomDataException exception)
            {
                error = exception.Message;
                return false;
            }
        }
    }
}
