using System;
using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>ある場所から、もう 1 つの場所が見えるか、見えないか。どちらかの家具を置いていなければ、どちらもかなわない。</summary>
    public sealed class ViewCondition : Condition
    {
        private readonly Place from;
        private readonly Place to;
        private readonly bool isVisible;

        /// <param name="from">見る場所。家具なら、その真ん中から正面の左右 45 度までを見る。</param>
        /// <param name="to">見られる場所。どこか 1 マスの中央が見えれば、見えるとする。</param>
        /// <param name="isVisible">見えるとかなうか。false なら、見えないとかなう。</param>
        public ViewCondition(Place from, Place to, bool isVisible)
        {
            this.from = from;
            this.to = to;
            this.isVisible = isVisible;
        }

        public override bool IsMet(RoomLayout layout)
        {
            var sight = new Sight(layout);
            var viewers = from.SpotsIn(layout).ToList();
            var targets = to.SpotsIn(layout).ToList();
            // 置いていない家具で「見えない」がかなうと、何もしないうちに印が付く
            if (viewers.Count == 0 || targets.Count == 0) return false;

            var isSeen = viewers.Any(viewer => targets.Any(target => target.Cells.Any(cell => Sees(sight, viewer, cell, target.Item?.Id))));
            return isSeen == isVisible;
        }

        public override HintMarks MarksIn(RoomLayout layout)
        {
            var sight = new Sight(layout);
            var viewers = from.SpotsIn(layout).ToList();
            var seen = FloorOf(layout.Room.Map).Where(cell => viewers.Any(viewer => Sees(sight, viewer, cell, null)));
            return new HintMarks(seen, isToAvoid: !isVisible);
        }

        private static bool Sees(Sight sight, Spot viewer, GridPoint cell, string targetId)
        {
            var x = viewer.Cells.Average(item => item.X) + 0.5;
            var y = viewer.Cells.Average(item => item.Y) + 0.5;
            return IsInFront(viewer.Item, cell.X + 0.5 - x, cell.Y + 0.5 - y) && sight.CanSee(x, y, cell, targetId);
        }

        private static bool IsInFront(PlacedFurniture viewer, double dx, double dy)
        {
            if (viewer == null) return true;

            var front = viewer.Rotation.Front();
            var ahead = dx * front.X + dy * front.Y;
            var aside = Math.Abs(dx * front.Y - dy * front.X);
            return ahead > 0 && aside <= ahead;
        }
    }
}
