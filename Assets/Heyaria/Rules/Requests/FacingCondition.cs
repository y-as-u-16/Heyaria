using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>家具の正面のすぐ前に、もう 1 つの家具があるか。いすが机に向かっているかに使う。</summary>
    public sealed class FacingCondition : Condition
    {
        private readonly Place who;
        private readonly Place to;

        /// <param name="who">向く家具。</param>
        /// <param name="to">すぐ前に要る場所。</param>
        public FacingCondition(Place who, Place to)
        {
            this.who = who;
            this.to = to;
        }

        public override bool IsMet(RoomLayout layout)
        {
            var wanted = new HashSet<GridPoint>(to.SpotsIn(layout).SelectMany(spot => spot.Cells));
            return who.SpotsIn(layout).Any(spot => CellsBefore(spot).Any(wanted.Contains));
        }

        public override HintMarks MarksIn(RoomLayout layout)
        {
            return new HintMarks(who.SpotsIn(layout).SelectMany(CellsBefore).Where(layout.Room.Map.IsFloorAt).Distinct());
        }

        private static IEnumerable<GridPoint> CellsBefore(Spot spot)
        {
            if (spot.Item == null) return Enumerable.Empty<GridPoint>();

            var front = spot.Item.Rotation.Front();
            return spot.Cells.Select(cell => new GridPoint(cell.X + front.X, cell.Y + front.Y)).Where(cell => !spot.Cells.Contains(cell));
        }
    }
}
