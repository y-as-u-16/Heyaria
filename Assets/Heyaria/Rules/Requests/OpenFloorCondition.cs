using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>何も置いていない、まとまった長方形の床があるか。縦横はどちら向きでもよく、ラグは敷いてあってよい。</summary>
    public sealed class OpenFloorCondition : Condition
    {
        private readonly int width;
        private readonly int depth;
        private readonly Place touching;

        /// <param name="width">要る幅。</param>
        /// <param name="depth">要る奥行き。</param>
        /// <param name="touching">空きが面する場所。家具なら、そのすぐとなりから空ける。どこでもよければ null。</param>
        public OpenFloorCondition(int width, int depth, Place touching = null)
        {
            this.width = width;
            this.depth = depth;
            this.touching = touching;
        }

        public override bool IsMet(RoomLayout layout)
        {
            var filled = FilledCells(layout);
            return Candidates(layout).Any(area => !area.Cells().Any(filled.Contains));
        }

        /// <summary>いちばん少ない片付けで空く範囲。</summary>
        public override HintMarks MarksIn(RoomLayout layout)
        {
            var filled = FilledCells(layout);
            var best = Candidates(layout).OrderBy(area => area.Cells().Count(filled.Contains)).Take(1);
            return new HintMarks(best.SelectMany(area => area.Cells()));
        }

        private static HashSet<GridPoint> FilledCells(RoomLayout layout)
        {
            return new HashSet<GridPoint>(layout.Placements.Where(item => !item.Furniture.IsFlat).SelectMany(item => item.Footprint.Cells()));
        }

        /// <summary>家具を除けば、床だけになる範囲。</summary>
        private IEnumerable<CellRect> Candidates(RoomLayout layout)
        {
            var map = layout.Room.Map;
            var wanted = touching?.SpotsIn(layout).SelectMany(CellsToOpen).ToList();
            var excluded = new HashSet<GridPoint>(touching?.SpotsIn(layout).Where(spot => spot.Item != null).SelectMany(spot => spot.Cells) ?? Enumerable.Empty<GridPoint>());
            var sizes = new[] { (Width: width, Depth: depth), (Width: depth, Depth: width) }.Distinct();
            return FloorOf(map)
                .SelectMany(corner => sizes.Select(size => new CellRect(corner, size.Width, size.Depth)))
                .Where(area => (wanted == null || wanted.Any(area.Contains)) && area.Cells().All(cell => map.IsFloorAt(cell) && !excluded.Contains(cell)));
        }

        private static IEnumerable<GridPoint> CellsToOpen(Spot spot)
        {
            if (spot.Item == null) return spot.Cells;

            return spot.Cells.SelectMany(cell => new[]
            {
                new GridPoint(cell.X - 1, cell.Y), new GridPoint(cell.X + 1, cell.Y), new GridPoint(cell.X, cell.Y - 1), new GridPoint(cell.X, cell.Y + 1),
            });
        }
    }
}
