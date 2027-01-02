using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>置き方から決まる条件。希望がかなったかと、引き渡しのセリフ選びに使う。</summary>
    public abstract class Condition
    {
        public abstract bool IsMet(RoomLayout layout);

        /// <summary>今の置き方で、かなえる手がかりになる床。</summary>
        public abstract HintMarks MarksIn(RoomLayout layout);

        private protected static IEnumerable<PlacedFurniture> ItemsOf(RoomLayout layout, IReadOnlyList<Furniture> furniture)
        {
            return layout.Placements.Where(item => furniture.Any(kind => kind.Id == item.Furniture.Id));
        }

        /// <summary>家具の床と、そのまわり 1 マスの床。大きな家具では、真下だけだと隠れて見えない。</summary>
        private protected static HintMarks FloorAround(RoomLayout layout, IEnumerable<PlacedFurniture> items)
        {
            var cells = items.Select(item => item.Footprint).SelectMany(spot => new CellRect(spot.TopLeft.Offset(-1, -1), spot.Width + 2, spot.Depth + 2).Cells());
            return new HintMarks(cells.Distinct().Where(layout.Room.Map.IsFloorAt));
        }

        private protected static IEnumerable<GridPoint> FloorOf(RoomMap map)
        {
            return new CellRect(new GridPoint(0, 0), map.Width, map.Depth).Cells().Where(map.IsFloorAt);
        }
    }

    /// <summary>ヒントで目印を付ける床。</summary>
    public sealed class HintMarks
    {
        internal static readonly HintMarks None = new HintMarks(new GridPoint[0]);

        internal HintMarks(IEnumerable<GridPoint> cells, bool isToAvoid = false)
        {
            Cells = cells.ToList().AsReadOnly();
            IsToAvoid = isToAvoid;
        }

        public IReadOnlyList<GridPoint> Cells { get; }

        /// <summary>避けるとかなう床か。false なら、使うとかなう床。</summary>
        public bool IsToAvoid { get; }
    }
}
