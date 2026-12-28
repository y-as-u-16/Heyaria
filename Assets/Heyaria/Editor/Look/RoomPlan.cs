using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>外に面した壁が向いている側。間取りの上が North。</summary>
    internal enum WallSide
    {
        None,
        North,
        South,
        West,
        East,
    }

    /// <summary>窓の穴。間取りの上での範囲。</summary>
    internal readonly struct WindowOpening
    {
        // 1 マスは約 40 cm しかなく、そのままでは窓に見えないので左右に広げる
        private const float Widen = 0.35f;

        public WindowOpening(string goalId, WallSide side, int line, float from, float to)
        {
            GoalId = goalId;
            Side = side;
            Line = line;
            From = from - Widen;
            To = to + Widen;
        }

        public string GoalId { get; }

        public WallSide Side { get; }

        /// <summary>壁のある行（North と South）か、列（West と East）。</summary>
        public int Line { get; }

        /// <summary>壁に沿った向きの始まり。North と South では X、West と East では Y。</summary>
        public float From { get; }

        public float To { get; }

        public bool IsAlongX => Side == WallSide.North || Side == WallSide.South;

        public float Middle => (From + To) / 2f;

        /// <summary>壁の厚みの真ん中にある点。</summary>
        public Vector3 At(float along, float height)
        {
            var wall = Line + 0.5f;
            return IsAlongX ? new Vector3(along, height, -wall) : new Vector3(wall, height, -along);
        }

        /// <summary>窓のある行か列の、窓の幅の中か。</summary>
        public bool Contains(float x, float y)
        {
            var along = IsAlongX ? x : y;
            return Mathf.FloorToInt(IsAlongX ? y : x) == Line && along > From && along < To;
        }
    }

    /// <summary>間取りから、どの壁が外に面しているかと、窓を開ける場所を決める。</summary>
    internal sealed class RoomPlan
    {
        private static readonly Dictionary<WallSide, GridPoint> Outward = new Dictionary<WallSide, GridPoint>
        {
            { WallSide.North, new GridPoint(0, -1) },
            { WallSide.South, new GridPoint(0, 1) },
            { WallSide.West, new GridPoint(-1, 0) },
            { WallSide.East, new GridPoint(1, 0) },
        };

        public RoomPlan(Room room)
        {
            Room = room;
            Windows = room.Goals.SelectMany(FindWindows).ToList();
        }

        public static IEnumerable<WallSide> Sides => Outward.Keys;

        public Room Room { get; }

        public RoomMap Map => Room.Map;

        public IReadOnlyList<WindowOpening> Windows { get; }

        public static Vector3 OutwardOf(WallSide side) => new Vector3(Outward[side].X, 0f, -Outward[side].Y);

        public CellKind KindAt(float x, float y) => KindAt(new GridPoint(Mathf.FloorToInt(x), Mathf.FloorToInt(y)));

        /// <summary>壁の中の点が窓の穴か。広げた分が角にかかっても、向きの違う壁は欠けさせない。</summary>
        public bool IsWindow(float x, float y)
        {
            var side = SideOf(new GridPoint(Mathf.FloorToInt(x), Mathf.FloorToInt(y)));
            return Windows.Any(window => window.Side == side && window.Contains(x, y));
        }

        /// <summary>その壁が外に面している側。角は North か South に入れる。部屋の中の壁なら None。</summary>
        public WallSide SideOf(GridPoint cell)
        {
            return KindAt(cell) == CellKind.Wall ? Sides.FirstOrDefault(side => IsOutsideBeyond(cell, Outward[side])) : WallSide.None;
        }

        private IEnumerable<WindowOpening> FindWindows(PassageGoal goal)
        {
            foreach (var side in Sides)
            {
                var step = Outward[side];
                var walls = goal.Cells.Select(cell => cell.Offset(step.X, step.Y)).Where(cell => SideOf(cell) == side).ToList();
                if (walls.Count == 0) continue;

                var line = step.X == 0 ? walls[0].Y : walls[0].X;
                var along = walls.Where(cell => (step.X == 0 ? cell.Y : cell.X) == line).Select(cell => step.X == 0 ? cell.X : cell.Y).ToList();
                yield return new WindowOpening(goal.Id, side, line, along.Min(), along.Max() + 1);
                yield break;
            }
        }

        private bool IsOutsideBeyond(GridPoint cell, GridPoint step)
        {
            for (var next = cell.Offset(step.X, step.Y); IsInMap(next); next = next.Offset(step.X, step.Y))
            {
                if (KindAt(next) != CellKind.Outside) return false;
            }

            return true;
        }

        private CellKind KindAt(GridPoint cell) => IsInMap(cell) ? Map.KindAt(cell) : CellKind.Outside;

        private bool IsInMap(GridPoint cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < Map.Width && cell.Y < Map.Depth;
    }
}
