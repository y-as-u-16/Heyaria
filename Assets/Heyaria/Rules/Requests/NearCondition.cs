using System;
using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>2 つの間が、決めたマス数以内か。壁の裏どうしは、近くても数えない。</summary>
    public sealed class NearCondition : Condition
    {
        private readonly Place what;
        private readonly Place to;
        private readonly int within;
        private readonly int count;

        /// <param name="what">近づけるもの。</param>
        /// <param name="to">近づける先。</param>
        /// <param name="within">間に空いていてよいマス数。隣どうしは 0。</param>
        /// <param name="count">同じ 1 つの先の近くに要る数。</param>
        public NearCondition(Place what, Place to, int within, int count = 1)
        {
            this.what = what;
            this.to = to;
            this.within = within;
            this.count = count;
        }

        public override bool IsMet(RoomLayout layout)
        {
            var sight = new Sight(layout);
            var items = what.SpotsIn(layout).ToList();
            return to.SpotsIn(layout).Any(target => items.Count(item => IsNear(sight, item.Cells, target.Cells)) >= count);
        }

        public override HintMarks MarksIn(RoomLayout layout) => new HintMarks(CellsAround(layout));

        internal IEnumerable<GridPoint> CellsAround(RoomLayout layout)
        {
            var sight = new Sight(layout);
            var targets = to.SpotsIn(layout).ToList();
            return FloorOf(layout.Room.Map).Where(cell => targets.Any(target => IsNear(sight, new[] { cell }, target.Cells)));
        }

        private bool IsNear(Sight sight, IReadOnlyList<GridPoint> cells, IReadOnlyList<GridPoint> others)
        {
            return cells.Any(cell => others.Any(other => GapBetween(cell, other) <= within && sight.IsSameSide(cell, other)));
        }

        private static int GapBetween(GridPoint a, GridPoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)) - 1;
    }

    /// <summary>2 つの間が、決めたマス数以上空いているか。壁で仕切られていれば、離れていることにする。どちらかの家具を置いていなければ、かなわない。</summary>
    public sealed class FarCondition : Condition
    {
        private readonly Place what;
        private readonly Place from;
        private readonly NearCondition tooNear;

        /// <param name="what">離すもの。</param>
        /// <param name="from">離す元。</param>
        /// <param name="atLeast">間に要るマス数。1 以上。</param>
        public FarCondition(Place what, Place from, int atLeast)
        {
            this.what = what;
            this.from = from;
            tooNear = new NearCondition(what, from, atLeast - 1);
        }

        public override bool IsMet(RoomLayout layout) => what.SpotsIn(layout).Any() && from.SpotsIn(layout).Any() && !tooNear.IsMet(layout);

        public override HintMarks MarksIn(RoomLayout layout) => new HintMarks(tooNear.CellsAround(layout), isToAvoid: true);
    }
}
