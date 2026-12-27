using System;

namespace Heyaria.Rules
{
    /// <summary>間取りのマスの位置。左上が (0, 0) で、X は右、Y は手前へ増える。</summary>
    public readonly struct GridPoint : IEquatable<GridPoint>
    {
        public GridPoint(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }

        public int Y { get; }

        public GridPoint Offset(int dx, int dy) => new GridPoint(X + dx, Y + dy);

        public bool Equals(GridPoint other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is GridPoint other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(X, Y);

        public override string ToString() => $"({X}, {Y})";
    }
}
