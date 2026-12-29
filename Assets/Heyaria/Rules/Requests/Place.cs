using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>希望の中で指す場所。玄関、窓（どれでも、または 1 つ）、家具の種類のどれか。</summary>
    public sealed class Place
    {
        private readonly string goalId;
        private readonly Furniture furniture;
        private readonly bool isEntrance;

        private Place(bool isEntrance, string goalId, Furniture furniture)
        {
            this.isEntrance = isEntrance;
            this.goalId = goalId;
            this.furniture = furniture;
        }

        /// <summary>入口に立つ人の場所。</summary>
        public static Place Entrance { get; } = new Place(true, null, null);

        /// <summary>どれかの窓。</summary>
        public static Place AnyWindow { get; } = new Place(false, null, null);

        public static Place Window(PassageGoal goal) => new Place(false, goal.Id, null);

        /// <summary>その種類の家具のどれか。</summary>
        public static Place Of(Furniture furniture) => new Place(false, null, furniture);

        /// <summary>当てはまるものを、1 つずつマスの集まりにして返す。</summary>
        internal IEnumerable<Spot> SpotsIn(RoomLayout layout)
        {
            if (isEntrance) return new[] { new Spot(new CellRect(layout.Room.Entrance, layout.Room.PassageWidth, layout.Room.PassageWidth).Cells(), null) };
            if (furniture != null) return layout.Placements.Where(item => item.Furniture.Id == furniture.Id).Select(item => new Spot(item.Footprint.Cells(), item));
            return layout.Room.Goals.Where(goal => goalId == null || goal.Id == goalId).Select(goal => new Spot(goal.Cells, null));
        }
    }

    /// <summary>部屋の中の、マスの集まり 1 つ。</summary>
    internal sealed class Spot
    {
        public Spot(IEnumerable<GridPoint> cells, PlacedFurniture item)
        {
            Cells = cells.ToList();
            Item = item;
        }

        public IReadOnlyList<GridPoint> Cells { get; }

        /// <summary>家具でなければ null。</summary>
        public PlacedFurniture Item { get; }
    }
}
