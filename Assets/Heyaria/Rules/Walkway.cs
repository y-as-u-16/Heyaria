using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>
    /// 入口から人が歩いて行ける範囲。人は PassageWidth 四方の大きさで、左上のマスを入口に合わせて立ち、上下左右に 1 マスずつ進む。
    /// </summary>
    internal sealed class Walkway
    {
        private readonly Room room;
        private readonly HashSet<GridPoint> obstacles;
        private readonly HashSet<GridPoint> reachedCells;

        public Walkway(Room room, HashSet<GridPoint> obstacles)
        {
            this.room = room;
            this.obstacles = obstacles;
            reachedCells = new HashSet<GridPoint>(Walk().SelectMany(position => BodyAt(position).Cells()));
        }

        public bool CanEnter => reachedCells.Count > 0;

        public IEnumerable<PassageGoal> FindBlockedGoals() => room.Goals.Where(goal => !goal.Cells.Any(reachedCells.Contains));

        private HashSet<GridPoint> Walk()
        {
            var visited = new HashSet<GridPoint>();
            var queue = new Queue<GridPoint>();
            if (CanStandAt(room.Entrance))
            {
                visited.Add(room.Entrance);
                queue.Enqueue(room.Entrance);
            }

            while (queue.Count > 0)
            {
                foreach (var next in Neighbors(queue.Dequeue()))
                {
                    if (visited.Contains(next) || !CanStandAt(next)) continue;

                    visited.Add(next);
                    queue.Enqueue(next);
                }
            }

            return visited;
        }

        // 1 回の探索で何百回も呼ぶので、ここではメモリを確保する Cells() と LINQ は使わない
        private bool CanStandAt(GridPoint position)
        {
            for (var dy = 0; dy < room.PassageWidth; dy++)
            {
                for (var dx = 0; dx < room.PassageWidth; dx++)
                {
                    var cell = position.Offset(dx, dy);
                    if (!room.Map.IsFloorAt(cell) || obstacles.Contains(cell)) return false;
                }
            }

            return true;
        }

        private CellRect BodyAt(GridPoint position) => new CellRect(position, room.PassageWidth, room.PassageWidth);

        private static IEnumerable<GridPoint> Neighbors(GridPoint position)
        {
            yield return position.Offset(1, 0);
            yield return position.Offset(-1, 0);
            yield return position.Offset(0, 1);
            yield return position.Offset(0, -1);
        }
    }
}
