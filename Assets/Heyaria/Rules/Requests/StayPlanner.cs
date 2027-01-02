using System;
using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>
    /// 引き渡した部屋で、住む人がどこをどう歩いて過ごすかを決める。
    /// 道が無い所は飛ばし、どこにも行けなければ玄関に立つので、場面は必ず終わる。
    /// </summary>
    public sealed class StayPlanner
    {
        /// <summary>体を動かすのに空ける、床の一辺。</summary>
        private const int ExerciseSize = 3;

        private const int LeastDeskWidth = 3;

        private const int MaxStays = 2;
        private const int MaxStaysTogether = 1;

        private readonly RoomLayout layout;
        private readonly RoomMap map;
        private readonly Strolling strolling;
        // 踏まない小物と、先に落ち着いた人が使っている床と席
        private readonly HashSet<GridPoint> taken = new HashSet<GridPoint>();

        private StayPlanner(RoomLayout layout)
        {
            this.layout = layout;
            map = layout.Room.Map;
            // クッションは踏まずによける。敷いてあるラグは歩いてよい
            taken.UnionWith(layout.Placements.Where(item => item.Furniture.IsWalkable && !item.Furniture.IsFlat).SelectMany(item => item.Footprint.Cells()));
            strolling = new Strolling(layout);
        }

        /// <param name="request">引き渡した依頼。</param>
        /// <param name="layout">引き渡した配置。</param>
        /// <returns>住む人の分。2 人なら、2 人目は 1 人目が使う所をよける。玄関に立てない人は除く。</returns>
        public static IReadOnlyList<ResidentStay> Plan(ResidentRequest request, RoomLayout layout)
        {
            var granted = new HashSet<string>(request.GrantedIn(layout).Select(wish => wish.Id));
            var wishes = request.Stays.Where(stay => stay.WishId == null || granted.Contains(stay.WishId)).ToList();
            var people = request.Residents.Count == 0 ? new string[] { null } : request.Residents.Select(resident => resident.Name).ToArray();
            var planner = new StayPlanner(layout);
            var plans = new List<ResidentStay>();
            if (!planner.strolling.CanStandAt(layout.Room.Entrance)) return plans.AsReadOnly();

            foreach (var who in people)
            {
                // 先の人が玄関から動けなければ、あとの人は入る所が無い
                if (plans.Any(plan => CellsOf(plan.Stays.Last()).Contains(layout.Room.Entrance))) break;

                plans.Add(planner.PlanFor(who, wishes.Where(stay => stay.Who == who).ToList(), people.Length == 1 ? MaxStays : MaxStaysTogether));
            }

            return plans.AsReadOnly();
        }

        private ResidentStay PlanFor(string who, IReadOnlyList<StayWish> wishes, int most)
        {
            var avoided = new HashSet<GridPoint>(taken);
            var stays = new List<Stay>();
            var here = layout.Room.Entrance;
            var possible = wishes.Where(wish => TryPlan(wish, layout.Room.Entrance) != null).ToList();
            foreach (var wish in possible.Skip(possible.Count - most))
            {
                // 玄関にクッションがあると、玄関からは行けても、ここからは戻って通れないことがある
                var stay = TryPlan(wish, here);
                if (stay == null) continue;

                stays.Add(stay.Saying(wish.Say));
                here = stay.Route.Last();
            }

            if (stays.Count == 0) stays.Add(LookAtWindow(here) ?? new Stay(StayKind.Look, new[] { here }, here.X + 0.5, here.Y + 0.5, 0, 1));
            taken.UnionWith(CellsOf(stays.Last()));
            return new ResidentStay(who, stays, avoided);
        }

        /// <summary>過ごしている人の体が入るマス。</summary>
        private static IEnumerable<GridPoint> CellsOf(Stay stay)
        {
            var center = new GridPoint((int)Math.Floor(stay.X), (int)Math.Floor(stay.Y));
            switch (stay.Kind)
            {
                case StayKind.Sleep: return stay.Item.Footprint.Cells();
                case StayKind.Look: return new[] { center };
                case StayKind.Sit:
                    // 足は、座った列の前のマスに出る
                    var isSideways = stay.Item.Rotation.IsSideways();
                    var row = stay.Item.Footprint.Cells().Where(cell => isSideways ? cell.Y == center.Y : cell.X == center.X).ToList();
                    return row.Concat(row.Select(cell => cell.Offset((int)stay.FaceX, (int)stay.FaceY))).Distinct();
                default: return new CellRect(center.Offset(-ExerciseSize / 2, -ExerciseSize / 2), ExerciseSize, ExerciseSize).Cells();
            }
        }

        private Stay TryPlan(StayWish wish, GridPoint here)
        {
            switch (wish.Kind)
            {
                case StayKind.Sit: return Sit(wish.At, here);
                case StayKind.Sleep: return Sleep(wish.At, here);
                case StayKind.Look: return wish.At == null ? LookAtWindow(here) : LookAt(wish.At, here);
                default: return Exercise(wish.Kind, here);
            }
        }

        private Stay Sit(Furniture at, GridPoint here)
        {
            var seats = Placed(at).SelectMany(item => SeatsOf(item).Select(seat => (Item: item, Seat: seat))).ToList();
            foreach (var (item, seat) in seats.OrderBy(pair => DistanceFromMiddle(pair.Item, pair.Seat)))
            {
                var front = item.Rotation.Front();
                // 1 マスのいすは机に寄せてあるので、背もたれの無い横からも座れる。ソファは、前に家具があると足がめり込む
                var steps = IsChair(item) ? Around(seat).Where(cell => !cell.Equals(seat.Offset(-front.X, -front.Y))) : new[] { FrontCellOf(item, seat) };
                var route = RouteTo(here, steps);
                if (route.Count == 0) continue;

                var along = DepthCenterOf(item, seat);
                return new Stay(StayKind.Sit, route, along.X, along.Y, front.X, front.Y, item);
            }

            return null;
        }

        private Stay Sleep(Furniture at, GridPoint here)
        {
            foreach (var item in Placed(at).Where(item => !item.Footprint.Cells().Any(taken.Contains)))
            {
                // 手前の長い辺から寝起きする。家具でふさがっていれば、足元や奥からでもよいが、枕の側は板があって入れない
                var front = item.Rotation.Front();
                var (toFootX, toFootY) = (front.Y, -front.X);
                var cells = item.Footprint.Cells().ToList();
                var route = RouteTo(here, cells.Select(cell => cell.Offset(front.X, front.Y)).Where(cell => !cells.Contains(cell)));
                if (route.Count == 0) route = RouteTo(here, cells.SelectMany(Around).Where(cell => !cells.Contains(cell) && !cells.Contains(cell.Offset(toFootX, toFootY))));
                if (route.Count == 0) continue;

                var (x, y) = CenterOf(item.Footprint);
                return new Stay(StayKind.Sleep, route, x, y, toFootX, toFootY, item);
            }

            return null;
        }

        private Stay LookAt(Furniture at, GridPoint here)
        {
            foreach (var item in Placed(at))
            {
                var cells = item.Footprint.Cells().ToList();
                var route = RouteTo(here, cells.SelectMany(Around).Where(cell => !cells.Contains(cell)));
                if (route.Count == 0) continue;

                var stand = route.Last();
                var (x, y) = CenterOf(item.Footprint);
                return new Stay(StayKind.Look, route, stand.X + 0.5, stand.Y + 0.5, x - stand.X - 0.5, y - stand.Y - 0.5);
            }

            return null;
        }

        private Stay LookAtWindow(GridPoint here)
        {
            var route = RouteTo(here, layout.Room.Goals.SelectMany(goal => goal.Cells));
            if (route.Count == 0) return null;

            var stand = route.Last();
            var goal = layout.Room.Goals.First(candidate => candidate.Cells.Contains(stand));
            var outside = Sides.First(side => goal.Cells.All(cell => !map.IsFloorAt(cell.Offset(side.X, side.Y))) || side.Equals(Sides.Last()));
            return new Stay(StayKind.Look, route, stand.X + 0.5, stand.Y + 0.5, outside.X, outside.Y);
        }

        private Stay Exercise(StayKind kind, GridPoint here)
        {
            var route = RouteTo(here, OpenCenters(ExerciseSize + 2));
            if (route.Count == 0) route = RouteTo(here, OpenCenters(ExerciseSize));
            return route.Count == 0 ? null : new Stay(kind, route, route.Last().X + 0.5, route.Last().Y + 0.5, 0, 1);
        }

        private IEnumerable<GridPoint> OpenCenters(int size)
        {
            return new CellRect(new GridPoint(0, 0), map.Width, map.Depth).Cells()
                .Where(center => new CellRect(center.Offset(-size / 2, -size / 2), size, size).Cells().All(CanUse));
        }

        private bool CanUse(GridPoint cell) => strolling.CanStandAt(cell) && !taken.Contains(cell);

        private IReadOnlyList<GridPoint> RouteTo(GridPoint here, IEnumerable<GridPoint> goals) => strolling.FindRouteToAny(here, goals, taken);

        private IEnumerable<PlacedFurniture> Placed(Furniture furniture) => layout.Placements.Where(item => item.Furniture.Id == furniture.Id);

        /// <summary>座れる所の、正面側のマス。両はしはひじ掛けなので、広い家具では除く。</summary>
        private IEnumerable<GridPoint> SeatsOf(PlacedFurniture item)
        {
            var front = item.Rotation.Front();
            var edge = item.Footprint.Cells().Where(cell => !item.Footprint.Contains(cell.Offset(front.X, front.Y))).ToList();
            var seats = edge.Count > 2 ? edge.Skip(1).Take(edge.Count - 2) : edge;
            return seats.Where(seat => !taken.Contains(seat) && HasLegRoom(FrontCellOf(item, seat)));
        }

        /// <summary>座った足を出せるマスか。机のように広くて低い台なら、下に入る。</summary>
        private bool HasLegRoom(GridPoint cell)
        {
            return CanUse(cell) || Placed(cell).Any(item => !item.Furniture.IsTall && !item.Furniture.IsSoft && item.Furniture.Width >= LeastDeskWidth);
        }

        private IEnumerable<PlacedFurniture> Placed(GridPoint cell) => layout.Placements.Where(item => item.Footprint.Contains(cell));

        private static GridPoint FrontCellOf(PlacedFurniture item, GridPoint seat) => seat.Offset(item.Rotation.Front().X, item.Rotation.Front().Y);

        private static (double X, double Y) DepthCenterOf(PlacedFurniture item, GridPoint seat)
        {
            var center = CenterOf(item.Footprint);
            return item.Rotation.IsSideways() ? (center.X, seat.Y + 0.5) : (seat.X + 0.5, center.Y);
        }

        private static double DistanceFromMiddle(PlacedFurniture item, GridPoint seat)
        {
            var (x, y) = CenterOf(item.Footprint);
            return Math.Abs(seat.X + 0.5 - x) + Math.Abs(seat.Y + 0.5 - y);
        }

        private static (double X, double Y) CenterOf(CellRect area) => (area.Cells().Average(cell => cell.X) + 0.5, area.Cells().Average(cell => cell.Y) + 0.5);

        private static bool IsChair(PlacedFurniture item) => item.Furniture.Width == 1 && item.Furniture.Depth == 1;

        private static readonly GridPoint[] Sides = { new GridPoint(0, -1), new GridPoint(-1, 0), new GridPoint(1, 0), new GridPoint(0, 1) };

        private static IEnumerable<GridPoint> Around(GridPoint cell) => Sides.Select(side => cell.Offset(side.X, side.Y));
    }
}
