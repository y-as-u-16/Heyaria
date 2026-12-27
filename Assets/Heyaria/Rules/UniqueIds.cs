using System;
using System.Collections.Generic;

namespace Heyaria.Rules
{
    internal static class UniqueIds
    {
        /// <param name="field">エラーに付ける、一覧の項目名。</param>
        /// <param name="idName">エラーに付ける、ID の項目名。</param>
        public static Dictionary<string, T> ToDictionary<T>(IReadOnlyList<T> items, Func<T, string> idOf, string field, string idName = "id")
        {
            var byId = new Dictionary<string, T>(StringComparer.Ordinal);
            for (var i = 0; i < items.Count; i++)
            {
                var id = idOf(items[i]);
                if (!byId.TryAdd(id, items[i])) throw new RoomDataException($"ID \"{id}\" が重複しています", $"{field}[{i}].{idName}");
            }

            return byId;
        }
    }
}
