using System;
using System.Linq;
using Heyaria.Rules;

namespace Heyaria.View
{
    /// <summary>部屋とお題の JSON を読む。失敗しても例外を外へ出さず、画面に出す文にして返す。</summary>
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

        public static bool TryLoadTheme(string json, out Theme theme, out string error)
        {
            Theme readTheme = null;
            var isLoaded = TryRead(() => readTheme = RoomDataLoader.LoadTheme(json), out error, json);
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
