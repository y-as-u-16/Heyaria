using System;
using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>家具の置き方を調べるルール。</summary>
    public static class PlacementRules
    {
        /// <summary>回して当たるとき、置ける場所を探す範囲（縦と横のずれの合計のマス数）。</summary>
        private const int MaxTurnShift = 4;

        /// <summary>回すときに試す、90 度の回数。270 度は 90 度と同じ広さが要るので、試しても変わらない。</summary>
        private const int MaxTurns = 2;

        /// <summary>家具 1 つの重なりと、部屋の通り道を調べる。</summary>
        /// <exception cref="ArgumentException">その ID の家具を置いていない。</exception>
        public static PlacementReport Inspect(RoomLayout layout, string placementId)
        {
            return new PlacementReport(FindOverlaps(layout, layout.Get(placementId)), FindBlockedGoals(layout));
        }

        /// <summary>すべての家具の重なりと、部屋の通り道を調べる。家具どうしの重なりは、両方の家具について返す。</summary>
        public static PlacementReport InspectAll(RoomLayout layout)
        {
            return new PlacementReport(layout.Placements.SelectMany(item => FindOverlaps(layout, item)), FindBlockedGoals(layout));
        }

        /// <summary>
        /// 通り道をふさいでいる家具の配置 ID。行けない行き先ごとに、すべてどければ行けるようになる、余分な家具の無い組を選ぶ。
        /// 組が何通りもあるときは、<paramref name="lastMovedId"/> の家具を優先して入れる。
        /// </summary>
        public static IReadOnlyList<string> FindBlockers(RoomLayout layout, string lastMovedId = null)
        {
            // 後から戻す家具ほど「戻せない」側に残りやすいので、最後に動かした家具を最後に試す
            var obstacles = FindObstacles(layout).OrderBy(item => item.Id == lastMovedId).ToList();
            return FindBlockedGoals(layout).SelectMany(goal => FindBlockers(layout.Room, obstacles, goal)).Distinct().ToList().AsReadOnly();
        }

        /// <summary>先に直すとよい所。無ければ null。</summary>
        /// <param name="layout">調べる配置。</param>
        /// <param name="lastMovedId">最後に動かした家具。原因の家具を選ぶときに優先する。</param>
        public static RoomTrouble FindTrouble(RoomLayout layout, string lastMovedId = null)
        {
            return RoomTrouble.FindFirst(layout, InspectAll(layout), FindBlockers(layout, lastMovedId), lastMovedId);
        }

        /// <summary>入口から歩いて行けない行き先と、そこにつながる床。</summary>
        public static IReadOnlyList<GridPoint> FindCutOffFloor(RoomLayout layout)
        {
            var obstacles = new HashSet<GridPoint>(FindObstacles(layout).SelectMany(item => item.Footprint.Cells()));
            var found = new HashSet<GridPoint>();
            var queue = new Queue<GridPoint>(FindBlockedGoals(layout).SelectMany(goal => goal.Cells));
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                if (!layout.Room.Map.IsFloorAt(cell) || obstacles.Contains(cell) || !found.Add(cell)) continue;

                queue.Enqueue(cell.Offset(1, 0));
                queue.Enqueue(cell.Offset(-1, 0));
                queue.Enqueue(cell.Offset(0, 1));
                queue.Enqueue(cell.Offset(0, -1));
            }

            return found.ToList().AsReadOnly();
        }

        /// <summary>重なっている家具を除いた配置。重なりが無ければ、元の配置をそのまま返す。</summary>
        public static RoomLayout WithoutOverlapping(RoomLayout layout)
        {
            var kept = layout.Placements.Where(item => !FindOverlaps(layout, item).Any()).ToList();
            return kept.Count == layout.Placements.Count ? layout : new RoomLayout(layout.Room, kept, layout.Style);
        }

        /// <summary>
        /// 90 度回す。そのままでは重なるときは、近くの置ける場所へずらす。それでも置けなければ、反対向きを試す。
        /// どちらの向きでも置けなければ false を返し、<paramref name="turned"/> は元の配置になる。
        /// </summary>
        /// <exception cref="ArgumentException">その ID の家具を置いていない。</exception>
        public static bool TryTurnNearby(RoomLayout layout, string placementId, TurnDirection direction, out RoomLayout turned)
        {
            // 敷くものは、反対を向けても見た目が変わらず、回ったことに気づけない
            var turns = layout.Get(placementId).Furniture.IsFlat ? 1 : MaxTurns;
            var wanted = layout;
            for (var i = 0; i < turns; i++)
            {
                wanted = wanted.Turn(placementId, direction);
                if (TryPlaceNearby(wanted, placementId, out turned)) return true;
            }

            turned = layout;
            return false;
        }

        private static bool TryPlaceNearby(RoomLayout layout, string placementId, out RoomLayout placed)
        {
            var position = layout.Get(placementId).Position;
            placed = NearestFirst(position).Select(cell => layout.Move(placementId, cell)).FirstOrDefault(candidate => !HasOverlap(candidate, placementId));
            return placed != null;
        }

        internal static bool HasOverlap(RoomLayout layout, string placementId) => FindOverlaps(layout, layout.Get(placementId)).Any();

        private static IEnumerable<GridPoint> NearestFirst(GridPoint center)
        {
            for (var distance = 0; distance <= MaxTurnShift; distance++)
            {
                for (var dx = -distance; dx <= distance; dx++)
                {
                    var dy = distance - Math.Abs(dx);
                    yield return center.Offset(dx, dy);
                    if (dy != 0) yield return center.Offset(dx, -dy);
                }
            }
        }

        private static IEnumerable<Overlap> FindOverlaps(RoomLayout layout, PlacedFurniture item)
        {
            var footprint = item.Footprint;
            var cellsByKind = footprint.Cells().ToLookup(layout.Room.Map.KindAt);
            if (cellsByKind.Contains(CellKind.Outside)) yield return new Overlap(OverlapKind.OutsideRoom, item.Id, cellsByKind[CellKind.Outside]);
            if (cellsByKind.Contains(CellKind.Wall)) yield return new Overlap(OverlapKind.Wall, item.Id, cellsByKind[CellKind.Wall]);
            if (item.Furniture.IsTall && cellsByKind.Contains(CellKind.Beam))
            {
                yield return new Overlap(OverlapKind.Beam, item.Id, cellsByKind[CellKind.Beam]);
            }

            foreach (var other in layout.Placements)
            {
                // ラグは家具の下に敷けるので、敷くものどうし、置くものどうしだけを比べる
                if (other.Id == item.Id || other.Furniture.IsFlat != item.Furniture.IsFlat) continue;

                var shared = footprint.Cells().Where(other.Footprint.Contains).ToList();
                if (shared.Count > 0) yield return new Overlap(OverlapKind.Furniture, item.Id, shared, other.Id);
            }
        }

        /// <summary>空の部屋に家具を 1 つずつ戻し、戻すと行き先へ行けなくなるものを集める。</summary>
        private static IEnumerable<string> FindBlockers(Room room, IEnumerable<PlacedFurniture> obstacles, PassageGoal goal)
        {
            var restored = new List<PlacedFurniture>();
            foreach (var item in obstacles)
            {
                if (FindBlockedGoals(room, restored.Append(item)).Contains(goal))
                {
                    yield return item.Id;
                }
                else
                {
                    restored.Add(item);
                }
            }
        }

        private static IEnumerable<PlacedFurniture> FindObstacles(RoomLayout layout) => layout.Placements.Where(item => !item.Furniture.IsWalkable);

        private static IEnumerable<PassageGoal> FindBlockedGoals(RoomLayout layout)
        {
            return FindBlockedGoals(layout.Room, FindObstacles(layout));
        }

        private static IEnumerable<PassageGoal> FindBlockedGoals(Room room, IEnumerable<PlacedFurniture> obstacles)
        {
            return new Walkway(room, new HashSet<GridPoint>(obstacles.SelectMany(item => item.Footprint.Cells()))).FindBlockedGoals();
        }
    }
}
