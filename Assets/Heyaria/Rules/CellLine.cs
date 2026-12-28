using System;

namespace Heyaria.Rules
{
    /// <summary>間取りの上に引いた線分。</summary>
    public readonly struct CellLine
    {
        private const double Parallel = 0.00001;

        private readonly double fromX;
        private readonly double fromY;
        private readonly double lengthX;
        private readonly double lengthY;

        public CellLine(double fromX, double fromY, double toX, double toY)
        {
            this.fromX = fromX;
            this.fromY = fromY;
            lengthX = toX - fromX;
            lengthY = toY - fromY;
        }

        /// <summary>線が、四方を <paramref name="margin"/> だけ広げたマスを通るか。負なら狭めたマスで調べる。</summary>
        public bool Crosses(GridPoint cell, double margin)
        {
            var enter = 0.0;
            var leave = 1.0;
            return Clip(fromX, lengthX, cell.X - margin, cell.X + 1 + margin, ref enter, ref leave)
                && Clip(fromY, lengthY, cell.Y - margin, cell.Y + 1 + margin, ref enter, ref leave)
                && enter <= leave;
        }

        /// <summary>線のうち、1 つの軸で範囲に入っている部分だけを残す。</summary>
        private static bool Clip(double from, double length, double low, double high, ref double enter, ref double leave)
        {
            if (Math.Abs(length) < Parallel) return from >= low && from <= high;

            var first = (low - from) / length;
            var second = (high - from) / length;
            enter = Math.Max(enter, Math.Min(first, second));
            leave = Math.Min(leave, Math.Max(first, second));
            return true;
        }
    }
}
