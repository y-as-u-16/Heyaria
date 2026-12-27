using System;
using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>
    /// 部屋と、置いた家具の並び。移動や回転は新しい配置を返す。
    /// 重なる置き方も表せるので、置いてよいかは <see cref="PlacementRules"/> で調べる。
    /// </summary>
    public sealed class RoomLayout
    {
        private readonly Dictionary<string, PlacedFurniture> byId;

        public RoomLayout(Room room, IEnumerable<PlacedFurniture> placements)
        {
            Room = room;
            Placements = placements.ToList().AsReadOnly();
            byId = UniqueIds.ToDictionary(Placements, item => item.Id, "placements");
        }

        public Room Room { get; }

        public IReadOnlyList<PlacedFurniture> Placements { get; }

        /// <exception cref="ArgumentException">その ID の家具を置いていない。</exception>
        public PlacedFurniture Get(string id)
        {
            return byId.TryGetValue(id, out var item) ? item : throw new ArgumentException($"配置 ID \"{id}\" の家具はありません");
        }

        /// <exception cref="ArgumentException">その ID の家具を置いていない。</exception>
        public RoomLayout Move(string id, GridPoint position) => Replace(Get(id).MovedTo(position));

        /// <summary>中心を保って 90 度回す。重なってもそのまま回すので、ずらして置くなら <see cref="PlacementRules.TryTurnNearby"/> を使う。</summary>
        /// <exception cref="ArgumentException">その ID の家具を置いていない。</exception>
        public RoomLayout Turn(string id, TurnDirection direction) => Replace(Get(id).Turned(direction));

        /// <exception cref="ArgumentException">その ID の家具を置いていないか、その家具では選べない色。</exception>
        public RoomLayout Paint(string id, string colorId) => Replace(Get(id).Painted(colorId));

        internal RoomLayout Add(PlacedFurniture item) => new RoomLayout(Room, Placements.Append(item));

        internal RoomLayout Remove(string id) => new RoomLayout(Room, Placements.Where(item => item.Id != id));

        private RoomLayout Replace(PlacedFurniture changed)
        {
            return new RoomLayout(Room, Placements.Select(item => item.Id == changed.Id ? changed : item));
        }
    }
}
