using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>決めた色の家具が、決めた数以上あるか。塗っていない家具も、見えている色で数える。</summary>
    public sealed class ColoredCondition : Condition
    {
        private readonly string colorId;
        private readonly int count;

        /// <param name="color">要る色。</param>
        /// <param name="count">その色の家具の、要る数。</param>
        public ColoredCondition(FurnitureColor color, int count)
        {
            colorId = color.Id;
            this.count = count;
        }

        public override bool IsMet(RoomLayout layout) => layout.Placements.Count(item => item.Color?.Id == colorId) >= count;

        public override HintMarks MarksIn(RoomLayout layout)
        {
            return FloorAround(layout, layout.Placements.Where(item => item.Color?.Id != colorId && item.Furniture.Colors.Any(color => color.Id == colorId)));
        }
    }

    /// <summary>決めた種類の家具が 1 つずつ、同じ色でそろっているか。</summary>
    public sealed class MatchingCondition : Condition
    {
        private readonly IReadOnlyList<Furniture> furniture;

        /// <param name="furniture">そろえる種類。</param>
        public MatchingCondition(IEnumerable<Furniture> furniture)
        {
            this.furniture = furniture.ToList();
        }

        public override bool IsMet(RoomLayout layout) => SharedColors(layout).Any();

        public override HintMarks MarksIn(RoomLayout layout) => FloorAround(layout, ItemsOf(layout, furniture));

        private IEnumerable<string> SharedColors(RoomLayout layout)
        {
            return furniture.Select(kind => ItemsOf(layout, new[] { kind }).Where(item => item.Color != null).Select(item => item.Color.Id))
                .Aggregate((shared, colors) => shared.Intersect(colors));
        }
    }

    /// <summary>決めた種類の家具に使っている色が、決めた数までか。必ず要る種類を決めると、それが部屋に無い間は満たさない。</summary>
    public sealed class PaletteCondition : Condition
    {
        private readonly IReadOnlyList<Furniture> furniture;
        private readonly int atMost;
        private readonly Furniture needed;

        /// <param name="furniture">色を数える種類。部屋に無い種類は数えない。</param>
        /// <param name="atMost">使ってよい色の数。</param>
        /// <param name="needed">必ず要る種類。無ければ null。</param>
        public PaletteCondition(IEnumerable<Furniture> furniture, int atMost, Furniture needed = null)
        {
            this.furniture = furniture.ToList();
            this.atMost = atMost;
            this.needed = needed;
        }

        public override bool IsMet(RoomLayout layout)
        {
            var hasNeeded = needed == null || ItemsOf(layout, new[] { needed }).Any();
            return hasNeeded && ItemsOf(layout, furniture).Where(item => item.Color != null).Select(item => item.Color.Id).Distinct().Count() <= atMost;
        }

        public override HintMarks MarksIn(RoomLayout layout) => FloorAround(layout, ItemsOf(layout, furniture));
    }
}
