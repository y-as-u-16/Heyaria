using System;
using System.Collections.Generic;

namespace Heyaria.Rules
{
    /// <summary>マス目にそった長方形の範囲。</summary>
    public readonly struct CellRect : IEquatable<CellRect>
    {
        public CellRect(GridPoint topLeft, int width, int depth)
        {
            TopLeft = topLeft;
            Width = width;
            Depth = depth;
        }

        public GridPoint TopLeft { get; }

        public int Width { get; }

        public int Depth { get; }

        public IEnumerable<GridPoint> Cells()
        {
            for (var dy = 0; dy < Depth; dy++)
            {
                for (var dx = 0; dx < Width; dx++) yield return TopLeft.Offset(dx, dy);
            }
        }

        public bool Contains(GridPoint cell)
        {
            // int のままだと、座標の上限の近くで引き算があふれる
            var dx = (long)cell.X - TopLeft.X;
            var dy = (long)cell.Y - TopLeft.Y;
            return dx >= 0 && dx < Width && dy >= 0 && dy < Depth;
        }

        public bool Equals(CellRect other) => TopLeft.Equals(other.TopLeft) && Width == other.Width && Depth == other.Depth;

        public override bool Equals(object obj) => obj is CellRect other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(TopLeft, Width, Depth);

        public override string ToString() => $"{TopLeft} {Width}x{Depth}";
    }
}
