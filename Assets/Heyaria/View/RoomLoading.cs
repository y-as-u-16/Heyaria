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

        /// <summary>雰囲気を読む。読めないものと見た目の無いものは飛ばし、1 つでも使えれば true を返す。</summary>
        /// <param name="jsons">雰囲気ごとの JSON。</param>
        /// <param name="looks">雰囲気ごとの見た目。</param>
        /// <param name="catalog">家具の一覧。</param>
        /// <param name="styles">使える雰囲気。</param>
        /// <param name="error">飛ばした理由。すべて使えれば空。</param>
        public static bool TryLoadStyles(IEnumerable<string> jsons, IReadOnlyCollection<RoomLook> looks, FurnitureCatalog catalog, out IReadOnlyList<RoomStyle> styles, out string error)
        {
            var loaded = new List<RoomStyle>();
            var errors = new List<string>();
            foreach (var json in jsons)
            {
                RoomStyle style = null;
                if (!TryRead(() => style = RoomDataLoader.LoadStyle(json, catalog), out var reason, json)) errors.Add(reason);
                else if (RoomLook.Find(looks, style) == null) errors.Add($"雰囲気 \"{style.Id}\" の見た目がありません");
                else loaded.Add(style);
            }

            styles = loaded;
            error = loaded.Count == 0 && errors.Count == 0 ? "雰囲気のデータがありません" : string.Join("\n", errors);
            return loaded.Count > 0;
        }

        /// <summary>2 つ目からの間取りを読む。読めないものは飛ばし、残りで遊べるようにする。</summary>
        /// <param name="jsons">間取りごとの JSON。</param>
        /// <param name="catalog">家具の一覧。</param>
        /// <param name="error">飛ばした理由。すべて使えれば空。</param>
        public static IReadOnlyList<RoomLayout> LoadRooms(IEnumerable<string> jsons, FurnitureCatalog catalog, out string error)
        {
            return LoadAll(jsons, json => RoomDataLoader.LoadRoom(json, catalog), out error);
        }

        /// <summary>依頼を読む。読めないものは飛ばし、残りで遊べるようにする。</summary>
        /// <param name="jsons">依頼ごとの JSON。</param>
        /// <param name="rooms">依頼で飾れる部屋。</param>
        /// <param name="catalog">家具の一覧。</param>
        /// <param name="error">飛ばした理由。すべて使えれば空。</param>
        public static IReadOnlyList<ResidentRequest> LoadRequests(IEnumerable<string> jsons, IReadOnlyList<Room> rooms, FurnitureCatalog catalog, out string error)
        {
            return LoadAll(jsons, json => RequestLoader.Load(json, rooms, catalog), out error);
        }

        private static IReadOnlyList<T> LoadAll<T>(IEnumerable<string> jsons, Func<string, T> load, out string error)
        {
            var loaded = new List<T>();
            var errors = new List<string>();
            foreach (var json in jsons)
            {
                if (!TryRead(() => loaded.Add(load(json)), out var reason, json)) errors.Add(reason);
            }

            error = string.Join("\n", errors);
            return loaded;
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
