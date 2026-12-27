using System.Collections.Generic;

namespace Heyaria.Rules
{
    public enum CellKind
    {
        Floor,
        Wall,

        /// <summary>梁の下の床。背の高い家具だけ置けない。</summary>
        Beam,

        /// <summary>建物の外。</summary>
        Outside,
    }

    /// <summary>間取り。1 文字が 1 マスで、# は壁、. は床、b は梁の下、空白は建物の外。</summary>
    public sealed class RoomMap
    {
        public const int MaxSize = 100;

        private readonly CellKind[,] cells;

        public RoomMap(IReadOnlyList<string> rows)
        {
            if (rows.Count == 0 || rows[0].Length == 0) throw new RoomDataException("間取りが空です", "map");
            if (rows.Count > MaxSize || rows[0].Length > MaxSize) throw new RoomDataException($"間取りは一辺 {MaxSize} マスまでにしてください", "map");

            Width = rows[0].Length;
            Depth = rows.Count;
            cells = new CellKind[Width, Depth];
            for (var y = 0; y < Depth; y++)
            {
                if (rows[y].Length != Width)
                {
                    throw new RoomDataException($"長さが {rows[y].Length} 文字です。map[0] と同じ {Width} 文字にそろえてください", $"map[{y}]");
                }

                for (var x = 0; x < Width; x++) cells[x, y] = Parse(rows[y][x], new GridPoint(x, y));
            }
        }

        public int Width { get; }

        public int Depth { get; }

        public CellKind KindAt(GridPoint cell)
        {
            var isInside = cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Depth;
            return isInside ? cells[cell.X, cell.Y] : CellKind.Outside;
        }

        /// <summary>床か。梁の下も床に数える。</summary>
        public bool IsFloorAt(GridPoint cell)
        {
            var kind = KindAt(cell);
            return kind == CellKind.Floor || kind == CellKind.Beam;
        }

        private static CellKind Parse(char symbol, GridPoint cell)
        {
            switch (symbol)
            {
                case '#': return CellKind.Wall;
                case '.': return CellKind.Floor;
                case 'b': return CellKind.Beam;
                case ' ': return CellKind.Outside;
                default: throw new RoomDataException($"{cell} に知らない文字 '{symbol}' があります。使えるのは # . b と空白です", $"map[{cell.Y}]");
            }
        }
    }
}
