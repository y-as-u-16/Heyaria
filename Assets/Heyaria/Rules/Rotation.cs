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
    }
}
