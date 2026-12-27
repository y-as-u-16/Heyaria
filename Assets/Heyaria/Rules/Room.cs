using System;
using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>家具を置く前の部屋。</summary>
    public sealed class Room
    {
        public Room(string id, string name, RoomMap map, int passageWidth, GridPoint entrance, IEnumerable<PassageGoal> goals)
        {
            Id = id;
            Name = name;
            Map = map;
            PassageWidth = passageWidth;
            Entrance = entrance;
            Goals = goals.ToList().AsReadOnly();
            RequireValidPassage();
        }

        public string Id { get; }

        public string Name { get; }

        public RoomMap Map { get; }

        /// <summary>人が通るのに要る幅（マス数）。</summary>
        public int PassageWidth { get; }

        /// <summary>歩き始めの場所。幅が 2 マス以上なら、人の左上のマス。</summary>
        public GridPoint Entrance { get; }

        public IReadOnlyList<PassageGoal> Goals { get; }

        private void RequireValidPassage()
        {
            var widest = Math.Min(Map.Width, Map.Depth);
            if (PassageWidth < 1 || PassageWidth > widest)
            {
                throw new RoomDataException($"passageWidth は 1 以上 {widest} 以下にしてください（今の値: {PassageWidth}）", "passageWidth");
            }

            if (!Map.IsFloorAt(Entrance)) throw new RoomDataException($"入口 {Entrance} が床の上にありません", "entrance");
            if (Goals.Count == 0) throw new RoomDataException("行き先（goals）を 1 つ以上書いてください", "goals");
            UniqueIds.ToDictionary(Goals, goal => goal.Id, "goals");

            for (var i = 0; i < Goals.Count; i++) RequireFloor(Goals[i], $"goals[{i}]");

            var walkway = new Walkway(this, new HashSet<GridPoint>());
            if (!walkway.CanEnter) throw new RoomDataException($"入口 {Entrance} から右下へ、{PassageWidth} マス四方の広さがありません", "entrance");
            foreach (var goal in walkway.FindBlockedGoals())
            {
                throw new RoomDataException($"家具が無くても、入口から行き先 \"{goal.Id}\" へ行けません");
            }
        }

        private void RequireFloor(PassageGoal goal, string field)
        {
            for (var i = 0; i < goal.Cells.Count; i++)
            {
                if (Map.IsFloorAt(goal.Cells[i])) continue;

                throw new RoomDataException($"行き先 \"{goal.Id}\" の {goal.Cells[i]} が床の上にありません", $"{field}.cells[{i}]");
            }
        }
    }
}
