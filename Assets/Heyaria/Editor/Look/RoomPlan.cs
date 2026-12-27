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

        public WindowOpening(string goalId, WallSide side, float from, float to)
        {
            GoalId = goalId;
            Side = side;
            From = from - Widen;
            To = to + Widen;
        }

        public string GoalId { get; }

        public WallSide Side { get; }

        /// <summary>壁に沿った向きの始まり。North と South では X、West と East では Y。</summary>
        public float From { get; }

        public float To { get; }

        public bool Contains(WallSide side, float along) => side == Side && along > From && along < To;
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
                var along = goal.Cells.Where(cell => SideOf(cell.Offset(step.X, step.Y)) == side).Select(cell => step.X == 0 ? cell.X : cell.Y).ToList();
                if (along.Count == 0) continue;

                yield return new WindowOpening(goal.Id, side, along.Min(), along.Max() + 1);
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
