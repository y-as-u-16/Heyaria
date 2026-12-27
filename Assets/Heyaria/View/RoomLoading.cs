using Heyaria.Rules;

namespace Heyaria.View
{
    /// <summary>部屋の JSON を読む。失敗しても例外を外へ出さず、画面に出す文にして返す。</summary>
    public static class RoomLoading
    {
        public static bool TryLoad(string furnitureJson, string roomJson, out RoomLayout layout, out string error)
        {
            layout = null;
            error = "";
            if (furnitureJson == null || roomJson == null)
            {
                error = "データのファイルが見つかりません";
                return false;
            }

            try
            {
                layout = RoomDataLoader.LoadRoom(roomJson, RoomDataLoader.LoadCatalog(furnitureJson));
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
