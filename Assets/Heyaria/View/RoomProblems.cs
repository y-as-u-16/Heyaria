using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;

namespace Heyaria.View
{
    /// <summary>赤く見せるものと、その理由。</summary>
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
            var blockers = report.IsPassable ? Array.Empty<string>() : PlacementRules.FindBlockers(layout, lastMovedId);
            furnitureIds = new HashSet<string>(report.Overlaps.Select(overlap => overlap.PlacementId).Concat(blockers));
            goalIds = new HashSet<string>(report.BlockedGoals.Select(goal => goal.Id));
            Trouble = RoomTrouble.FindFirst(layout, report, blockers, lastMovedId);
            CutOffFloor = report.IsPassable ? Array.Empty<GridPoint>() : PlacementRules.FindCutOffFloor(layout);
        }

        private RoomProblems()
        {
            furnitureIds = new HashSet<string>();
            goalIds = new HashSet<string>();
            CutOffFloor = Array.Empty<GridPoint>();
        }

        public bool IsEmpty => furnitureIds.Count == 0 && goalIds.Count == 0;

        /// <summary>先に直すとよい所。無ければ null。</summary>
        public RoomTrouble Trouble { get; }

        /// <summary>入口から歩いて行けない床のうち、行き先につながる所。</summary>
        public IReadOnlyList<GridPoint> CutOffFloor { get; }

        /// <summary>何かと重なっているか、通り道をふさいでいる。</summary>
        public bool HasFurniture(string placementId) => furnitureIds.Contains(placementId);

        /// <summary>入口から歩いて行けない。</summary>
        public bool HasGoal(string goalId) => goalIds.Contains(goalId);
    }
}
