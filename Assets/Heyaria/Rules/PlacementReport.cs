using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    public enum OverlapKind
    {
        OutsideRoom,
        Wall,
        Beam,
        Furniture,
    }

    /// <summary>家具が何と、どのマスで重なっているか。</summary>
    public sealed class Overlap
    {
        internal Overlap(OverlapKind kind, string placementId, IEnumerable<GridPoint> cells, string otherPlacementId = null)
        {
            Kind = kind;
            PlacementId = placementId;
            Cells = cells.ToList().AsReadOnly();
            OtherPlacementId = otherPlacementId;
        }

        public OverlapKind Kind { get; }

        /// <summary>調べた家具の配置 ID（家具の種類の ID ではない）。</summary>
        public string PlacementId { get; }

        public IReadOnlyList<GridPoint> Cells { get; }

        /// <summary>重なった相手の配置 ID。相手が家具でなければ null。</summary>
        public string OtherPlacementId { get; }
    }

    /// <summary>配置を調べた結果。</summary>
    public sealed class PlacementReport
    {
        internal PlacementReport(IEnumerable<Overlap> overlaps, IEnumerable<PassageGoal> blockedGoals)
        {
            Overlaps = overlaps.ToList().AsReadOnly();
            BlockedGoals = blockedGoals.ToList().AsReadOnly();
        }

        public IReadOnlyList<Overlap> Overlaps { get; }

        /// <summary>入口から歩いて行けない行き先。</summary>
        public IReadOnlyList<PassageGoal> BlockedGoals { get; }

        /// <summary>重なりが無いか。通り道をふさいでいても true になる。</summary>
        public bool CanPlace => Overlaps.Count == 0;

        public bool IsPassable => BlockedGoals.Count == 0;
    }
}
