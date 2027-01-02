using System;
using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>
    /// 飾った部屋の中を、人の目線で見て歩くときの、立てるマスと道順。
    /// 見て回るだけなので、入口から行けない所でも、床が空いていれば立てる。
    /// </summary>
    public sealed class Strolling
    {
        // 行きたい点が壁の表面ちょうどでも、手前の床を選べるように、壁を少し狭めて調べる
        private const double WallMargin = -0.01;

        private readonly RoomMap map;
        private readonly HashSet<GridPoint> obstacles;
        private readonly List<GridPoint> walls;

        public Strolling(RoomLayout layout)
        {
            map = layout.Room.Map;
            obstacles = new HashSet<GridPoint>(layout.Placements.Where(item => !item.Furniture.IsWalkable).SelectMany(item => item.Footprint.Cells()));
            walls = Cells().Where(cell => map.KindAt(cell) == CellKind.Wall).ToList();
        }

        public bool CanStandAt(GridPoint cell) => map.IsFloorAt(cell) && !obstacles.Contains(cell);

        /// <summary>その点にいちばん近い、立てるマスを探す。</summary>
        /// <param name="x">間取りの X。マスの中央は、マスの X に 0.5 を足した値。</param>
        /// <param name="y">間取りの Y。</param>
        /// <param name="cell">見つけたマス。</param>
        /// <returns>どこにも立てなければ false。</returns>
        public bool TryFindStand(double x, double y, out GridPoint cell)
        {
            return TryFindNearest(Cells().Where(CanStandAt), x, y, out cell);
        }

        /// <summary>
        /// 歩いて行けるマスのうち、行きたい点にいちばん近い所までの道順。1 マスずつ、上下左右に進む。
        /// 壁の裏の床のほうが近くても選ばない。壁のこちら側に行ける床が無ければ動かない。
        /// </summary>
        /// <param name="from">今いるマス。</param>
        /// <param name="x">行きたい点の、間取りの X。</param>
        /// <param name="y">行きたい点の、間取りの Y。</param>
        /// <returns>先頭は今いるマス。今いるマスに立てなければ空。</returns>
        public IReadOnlyList<GridPoint> FindRoute(GridPoint from, double x, double y)
        {
            var previous = Explore(from);
            if (previous.Count == 0) return Array.Empty<GridPoint>();
            if (!TryFindNearest(previous.Keys.Where(near => IsSameSide(near, x, y)), x, y, out var cell)) cell = from;

            return Trace(previous, from, cell);
        }

        /// <summary>行き先のうち、いちばん少なく歩いて行けるマスまでの道順。</summary>
        /// <param name="from">今いるマス。</param>
        /// <param name="goals">行き先。立てないマスが混ざっていてもよい。</param>
        /// <param name="avoided">通りも立ちもしないマス。</param>
        /// <returns>先頭は今いるマス。どこにも行けなければ空。</returns>
        internal IReadOnlyList<GridPoint> FindRouteToAny(GridPoint from, IEnumerable<GridPoint> goals, ICollection<GridPoint> avoided)
        {
            var wanted = new HashSet<GridPoint>(goals);
            var previous = Explore(from, avoided);
            var found = previous.Keys.Where(wanted.Contains).Take(1).ToList();
            return found.Count == 0 ? Array.Empty<GridPoint>() : Trace(previous, from, found[0]);
        }

        private static IReadOnlyList<GridPoint> Trace(IReadOnlyDictionary<GridPoint, GridPoint> previous, GridPoint from, GridPoint cell)
        {
            var route = new List<GridPoint> { cell };
            while (!cell.Equals(from))
            {
                cell = previous[cell];
                route.Add(cell);
            }

            route.Reverse();
            return route.AsReadOnly();
        }

        private IEnumerable<GridPoint> Cells() => new CellRect(new GridPoint(0, 0), map.Width, map.Depth).Cells();

        /// <summary>そのマスの中央と点の間に、壁が無いか。</summary>
        private bool IsSameSide(GridPoint cell, double x, double y)
        {
            var line = new CellLine(cell.X + 0.5, cell.Y + 0.5, x, y);
            return !walls.Any(wall => line.Crosses(wall, WallMargin));
        }

        /// <summary>歩いて行けるすべてのマスと、その 1 つ前のマス。近い順に並ぶ。</summary>
        private Dictionary<GridPoint, GridPoint> Explore(GridPoint from, ICollection<GridPoint> avoided = null)
        {
            var previous = new Dictionary<GridPoint, GridPoint>();
            if (!CanStandAt(from)) return previous;

            previous.Add(from, from);
            var queue = new Queue<GridPoint>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var next in new[] { cell.Offset(1, 0), cell.Offset(-1, 0), cell.Offset(0, 1), cell.Offset(0, -1) })
                {
                    if (previous.ContainsKey(next) || !CanStandAt(next) || (avoided != null && avoided.Contains(next))) continue;

                    previous.Add(next, cell);
                    queue.Enqueue(next);
                }
            }

            return previous;
        }

        private static bool TryFindNearest(IEnumerable<GridPoint> cells, double x, double y, out GridPoint nearest)
        {
            nearest = default;
            var shortest = double.PositiveInfinity;
            foreach (var cell in cells)
            {
                var dx = cell.X + 0.5 - x;
                var dy = cell.Y + 0.5 - y;
                var distance = dx * dx + dy * dy;
                if (distance >= shortest) continue;

                shortest = distance;
                nearest = cell;
            }

            return !double.IsPositiveInfinity(shortest);
        }
    }
}
