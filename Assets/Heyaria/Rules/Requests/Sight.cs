using System;
using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>床の上の見通し。壁と、背が高くて幅のある家具でさえぎられる。</summary>
    internal sealed class Sight
    {
        // 壁の角をかすめるだけの線は、さえぎられたことにしない
        private const double Margin = -0.01;
        private const int MinScreenSize = 2;

        private readonly RoomMap map;
        private readonly Dictionary<GridPoint, string> screens = new Dictionary<GridPoint, string>();

        public Sight(RoomLayout layout)
        {
            map = layout.Room.Map;
            foreach (var item in layout.Placements.Where(item => IsScreen(item.Furniture)))
            {
                foreach (var cell in item.Footprint.Cells()) screens[cell] = item.Id;
            }
        }

        /// <summary>その点から、マスの中央が見えるか。</summary>
        /// <param name="x">見る点の、間取りの X。</param>
        /// <param name="y">見る点の、間取りの Y。</param>
        /// <param name="cell">見られるマス。</param>
        /// <param name="targetId">見られる家具の配置 ID。自分自身にはさえぎられない。家具でなければ null。</param>
        public bool CanSee(double x, double y, GridPoint cell, string targetId = null) => IsClear(x, y, cell, between => IsScreened(between, targetId));

        /// <summary>2 つのマスの中央の間に、壁が無いか。</summary>
        public bool IsSameSide(GridPoint from, GridPoint to) => IsClear(from.X + 0.5, from.Y + 0.5, to, IsWall);

        /// <summary>ランプのように細いものは、向こうが見えるので数えない。</summary>
        private static bool IsScreen(Furniture furniture) => furniture.IsTall && Math.Min(furniture.Width, furniture.Depth) >= MinScreenSize;

        private bool IsWall(GridPoint cell) => map.KindAt(cell) == CellKind.Wall;

        private bool IsScreened(GridPoint cell, string targetId) => IsWall(cell) || (screens.TryGetValue(cell, out var id) && id != targetId);

        private static bool IsClear(double x, double y, GridPoint to, Func<GridPoint, bool> isBlocked)
        {
            var line = new CellLine(x, y, to.X + 0.5, to.Y + 0.5);
            var left = Math.Min((int)Math.Floor(x), to.X);
            var top = Math.Min((int)Math.Floor(y), to.Y);
            var width = Math.Max((int)Math.Floor(x), to.X) - left + 1;
            var depth = Math.Max((int)Math.Floor(y), to.Y) - top + 1;
            return !new CellRect(new GridPoint(left, top), width, depth).Cells().Any(cell => isBlocked(cell) && line.Crosses(cell, Margin));
        }
    }
}
