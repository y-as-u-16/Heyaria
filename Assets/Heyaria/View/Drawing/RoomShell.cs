using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>光を焼き込んでいない部屋の、単色の床と壁。壁は低くして、どの向きから見ても家具が隠れないようにする。</summary>
    internal sealed class RoomShell : IRoomShell
    {
        private const float WallHeight = 0.6f;
        private const float FloorThickness = 0.3f;

        // 床と同じ高さにすると、重なった面がちらつく
        private const float MarkHeight = 0.02f;

        private readonly BlockFactory blocks;
        private readonly Dictionary<string, List<Renderer>> goals;

        public RoomShell(Room room, BlockFactory blocks, Transform parent)
        {
            this.blocks = blocks;
            foreach (var block in MapBlocks.Split(room.Map)) CreateBlock(block, parent);
            blocks.Create("Entrance", parent, BoardSpace.BoundsOf(new CellRect(room.Entrance, room.PassageWidth, room.PassageWidth), MarkHeight), BlockColors.Entrance);
            goals = room.Goals.ToDictionary(goal => goal.Id, goal => goal.Cells.Select(cell => CreateGoal(goal, cell, parent)).ToList());
        }

        public void Follow(Quaternion cameraRotation, float deltaTime)
        {
        }

        public void Show(RoomProblems problems)
        {
            foreach (var goal in goals)
            {
                var color = problems.HasGoal(goal.Key) ? BlockColors.Problem : BlockColors.Goal;
                foreach (var renderer in goal.Value) blocks.Paint(renderer, color);
            }
        }

        private void CreateBlock(MapBlock block, Transform parent)
        {
            var top = block.Kind == CellKind.Wall ? WallHeight : 0f;
            var bounds = BoardSpace.BoundsOf(block.Cells, top + FloorThickness);
            bounds.center += Vector3.down * FloorThickness;
            blocks.Create(block.Kind.ToString(), parent, bounds, ColorOf(block.Kind));
        }

        private Renderer CreateGoal(PassageGoal goal, GridPoint cell, Transform parent)
        {
            return blocks.Create($"Goal {goal.Id}", parent, BoardSpace.BoundsOf(new CellRect(cell, 1, 1), MarkHeight), BlockColors.Goal);
        }

        private static Color ColorOf(CellKind kind)
        {
            switch (kind)
            {
                case CellKind.Wall: return BlockColors.Wall;
                case CellKind.Beam: return BlockColors.FloorUnderBeam;
                default: return BlockColors.Floor;
            }
        }
    }
}
