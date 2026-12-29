namespace Heyaria.Rules
{
    /// <summary>真上から見て、時計回りに回した角度。</summary>
    public enum Rotation
    {
        Deg0 = 0,
        Deg90 = 90,
        Deg180 = 180,
        Deg270 = 270,
    }

    public enum TurnDirection
    {
        Clockwise,
        CounterClockwise,
    }

    public static class RotationExtensions
    {
        private const int QuarterTurn = 90;
        private const int FullTurn = 360;

        public static Rotation Turned(this Rotation rotation, TurnDirection direction)
        {
            var delta = direction == TurnDirection.Clockwise ? QuarterTurn : FullTurn - QuarterTurn;
            return (Rotation)(((int)rotation + delta) % FullTurn);
        }

        /// <summary>幅と奥行きが入れ替わる向きか。</summary>
        public static bool IsSideways(this Rotation rotation) => rotation == Rotation.Deg90 || rotation == Rotation.Deg270;

        /// <summary>家具の正面の向き。回していなければ、手前（Y が増える側）を向く。</summary>
        internal static GridPoint Front(this Rotation rotation)
        {
            switch (rotation)
            {
                case Rotation.Deg90: return new GridPoint(-1, 0);
                case Rotation.Deg180: return new GridPoint(0, -1);
                case Rotation.Deg270: return new GridPoint(1, 0);
                default: return new GridPoint(0, 1);
            }
        }
    }
}
