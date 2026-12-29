using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;

namespace Heyaria.View
{
    /// <summary>赤く見せるもの。</summary>
    public sealed class RoomProblems
    {
        public static readonly RoomProblems None = new RoomProblems();

        private readonly HashSet<string> furnitureIds;
        private readonly HashSet<string> goalIds;

        /// <param name="layout">調べる配置。</param>
        /// <param name="lastMovedId">最後に動かした家具。通り道をふさいだ家具を選ぶときに優先する。</param>
        public RoomProblems(RoomLayout layout, string lastMovedId = null)
        {
            var report = PlacementRules.InspectAll(layout);
            var blockers = report.IsPassable ? Enumerable.Empty<string>() : PlacementRules.FindBlockers(layout, lastMovedId);
            furnitureIds = new HashSet<string>(report.Overlaps.Select(overlap => overlap.PlacementId).Concat(blockers));
            goalIds = new HashSet<string>(report.BlockedGoals.Select(goal => goal.Id));
        }

        private RoomProblems()
        {
            furnitureIds = new HashSet<string>();
            goalIds = new HashSet<string>();
        }

        public bool IsEmpty => furnitureIds.Count == 0 && goalIds.Count == 0;

        /// <summary>何かと重なっているか、通り道をふさいでいる。</summary>
        public bool HasFurniture(string placementId) => furnitureIds.Contains(placementId);

        /// <summary>入口から歩いて行けない。</summary>
        public bool HasGoal(string goalId) => goalIds.Contains(goalId);
    }
}
