using Heyaria.Rules;

namespace Heyaria.View
{
    /// <summary>部屋の JSON を読む。失敗しても例外を外へ出さず、画面に出す文にして返す。</summary>
    public static class RoomLoading
    {
        public static bool TryLoad(string furnitureJson, string roomJson, out FurnitureCatalog catalog, out RoomLayout layout, out string error)
        {
            catalog = null;
            layout = null;
            error = "";
            if (furnitureJson == null || roomJson == null)
            {
                error = "データのファイルが見つかりません";
                return false;
            }

            try
            {
                catalog = RoomDataLoader.LoadCatalog(furnitureJson);
                layout = RoomDataLoader.LoadRoom(roomJson, catalog);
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
