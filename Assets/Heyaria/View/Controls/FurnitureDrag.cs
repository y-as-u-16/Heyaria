using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>つかんだ家具を、指の動きに合わせてどのマスへ動かすか。</summary>
    public sealed class FurnitureDrag
    {
        // 半マスちょうどで切り替えると、マスの境目で指を止めたときに家具が震える
        private const float SwitchDistance = 0.6f;

        private readonly CellRect start;
        private readonly Vector3 grabbedPoint;
        private readonly RoomMap map;

        public FurnitureDrag(PlacedFurniture item, Vector3 grabbedPoint, RoomMap map)
        {
            this.grabbedPoint = grabbedPoint;
            this.map = map;
            start = item.Footprint;
            Id = item.Id;
            Position = start.TopLeft;
        }

        public string Id { get; }

        public GridPoint StartPosition => start.TopLeft;

        public GridPoint Position { get; private set; }

        /// <summary>つかんだ場所の高さ。同じ高さの面の上で指を追うと、指と家具がずれない。</summary>
        public float GrabbedHeight => grabbedPoint.y;

        /// <summary>つかんだ点が <paramref name="point"/> に来るように動かす。間取りの外へは出さない。</summary>
        public void MoveTo(Vector3 point)
        {
            var movement = BoardSpace.ToCells(point - grabbedPoint);
            Position = new GridPoint(
                Snap(Position.X, start.TopLeft.X + movement.x, map.Width - start.Width),
                Snap(Position.Y, start.TopLeft.Y + movement.y, map.Depth - start.Depth));
        }

        private static int Snap(int current, float wanted, int max)
        {
            var inside = Mathf.Clamp(wanted, 0f, Mathf.Max(0, max));
            return Mathf.Abs(inside - current) > SwitchDistance ? Mathf.RoundToInt(inside) : current;
        }
    }
}
