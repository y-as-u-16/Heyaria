using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>入口から歩いて行けるべき場所（窓やベランダ）。どれか 1 マスに行ければよい。</summary>
    public sealed class PassageGoal
    {
        public PassageGoal(string id, string name, IEnumerable<GridPoint> cells)
        {
            Id = id;
            Name = name;
            Cells = cells.ToList().AsReadOnly();
            if (Cells.Count == 0) throw new RoomDataException($"行き先 \"{id}\" の cells を 1 つ以上書いてください", "cells");
        }

        public string Id { get; }

        public string Name { get; }

        public IReadOnlyList<GridPoint> Cells { get; }
    }
}
