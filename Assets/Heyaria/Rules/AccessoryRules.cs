using System;
using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    public enum AddOutcome
    {
        Added,

        /// <summary>その種類は、もう上限まで置いてある。</summary>
        LimitReached,

        /// <summary>重ならず、通り道もふさがずに置ける場所が無い。</summary>
        NoSpace,
    }

    /// <summary>小物を足した結果。</summary>
    public sealed class AccessoryAddition
    {
        internal AccessoryAddition(AddOutcome outcome, RoomLayout layout, string placementId = null)
        {
            Outcome = outcome;
            Layout = layout;
            PlacementId = placementId;
        }

        public AddOutcome Outcome { get; }

        /// <summary>足したあとの配置。足せなかったときは元の配置。</summary>
        public RoomLayout Layout { get; }

        /// <summary>足した小物の配置 ID。足せなかったときは null。</summary>
        public string PlacementId { get; }
    }

    /// <summary>小物を足す・しまうルール。</summary>
    public static class AccessoryRules
    {
        public static int CountOf(RoomLayout layout, Furniture accessory) => layout.Placements.Count(item => item.Furniture.Id == accessory.Id);

        public static bool IsFull(RoomLayout layout, Furniture accessory) => CountOf(layout, accessory) >= accessory.Limit;

        /// <summary>小物を、<paramref name="near"/> にいちばん近い、置ける場所に足す。</summary>
        /// <exception cref="ArgumentException">小物ではない。</exception>
        public static AccessoryAddition Add(RoomLayout layout, Furniture accessory, GridPoint near) => Add(layout, accessory, near, accessory.Limit);

        /// <param name="layout">今の配置。</param>
        /// <param name="accessory">足す小物。</param>
        /// <param name="near">足したい場所。</param>
        /// <param name="limit">部屋に置ける数。お礼でもらう家具は、もらった数。</param>
        /// <param name="isVisible">足したあとの配置で、その配置 ID の小物が見えるか。見える場所を先に選ぶ。省くと、どこでも見えることにする。</param>
        /// <inheritdoc cref="Add(RoomLayout, Furniture, GridPoint)"/>
        public static AccessoryAddition Add(RoomLayout layout, Furniture accessory, GridPoint near, int limit, Func<RoomLayout, string, bool> isVisible = null)
        {
            RequireAccessory(accessory);
            if (CountOf(layout, accessory) >= limit) return new AccessoryAddition(AddOutcome.LimitReached, layout);

            var id = UnusedId(layout, accessory);
            var candidates = Candidates(layout.Room.Map, id, accessory, near).Select(layout.Add).Where(candidate => !PlacementRules.HasOverlap(candidate, id));
            RoomLayout hidden = null;
            foreach (var candidate in candidates)
            {
                if (PlacementRules.FindBlockers(candidate, id).Contains(id)) continue;
                if (isVisible == null || isVisible(candidate, id)) return new AccessoryAddition(AddOutcome.Added, candidate, id);

                hidden ??= candidate;
            }

            // 隠れる場所しか無くても、足せないよりはよい
            return hidden == null
                ? new AccessoryAddition(AddOutcome.NoSpace, layout)
                : new AccessoryAddition(AddOutcome.Added, hidden, id);
        }

        /// <exception cref="ArgumentException">その ID の小物を置いていない。</exception>
        public static RoomLayout PutAway(RoomLayout layout, string placementId)
        {
            RequireAccessory(layout.Get(placementId).Furniture);
            return layout.Remove(placementId);
        }

        private static void RequireAccessory(Furniture furniture)
        {
            if (!furniture.IsAccessory) throw new ArgumentException($"家具 \"{furniture.Id}\" は小物ではありません");
        }

        private static string UnusedId(RoomLayout layout, Furniture accessory)
        {
            var used = new HashSet<string>(layout.Placements.Select(item => item.Id));
            return Enumerable.Range(1, used.Count + 1).Select(number => $"{accessory.Id}-{number}").First(id => !used.Contains(id));
        }

        /// <summary>回さない置き方を近い順に、それで置けなければ 90 度回した置き方を近い順に試す。</summary>
        private static IEnumerable<PlacedFurniture> Candidates(RoomMap map, string id, Furniture accessory, GridPoint near)
        {
            return new[] { Rotation.Deg0, Rotation.Deg90 }.SelectMany(rotation => new CellRect(new GridPoint(0, 0), map.Width, map.Depth).Cells()
                .Select(cell => new PlacedFurniture(id, accessory, cell, rotation))
                .OrderBy(item => SquaredDistance(item.Footprint, near)));
        }

        private static double SquaredDistance(CellRect cells, GridPoint point)
        {
            var dx = cells.TopLeft.X + cells.Width / 2.0 - (point.X + 0.5);
            var dy = cells.TopLeft.Y + cells.Depth / 2.0 - (point.Y + 0.5);
            return dx * dx + dy * dy;
        }
    }
}
