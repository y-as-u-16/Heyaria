using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>間取りのマスと 3D 空間の対応。1 マスが 1 で、マスの X は右、Y は手前（Z の負の向き）へ増える。</summary>
    public static class BoardSpace
    {
        public static Vector3 CenterOf(CellRect cells)
        {
            return new Vector3(cells.TopLeft.X + cells.Width / 2f, 0f, -(cells.TopLeft.Y + cells.Depth / 2f));
        }

        public static Bounds BoundsOf(CellRect cells, float height)
        {
            return new Bounds(CenterOf(cells) + Vector3.up * (height / 2f), new Vector3(cells.Width, height, cells.Depth));
        }

        /// <summary>その点があるマス。</summary>
        public static GridPoint ToCell(Vector3 point) => new GridPoint(Mathf.FloorToInt(point.x), Mathf.FloorToInt(-point.z));

        /// <summary>3D 空間でのずれを、マスの X と Y のずれに直す。</summary>
        public static Vector2 ToCells(Vector3 movement) => new Vector2(movement.x, -movement.z);

        /// <summary>回していない家具は、正面が手前（Z の負の向き）を向く。</summary>
        public static Quaternion ToWorld(Rotation rotation) => Quaternion.Euler(0f, (int)rotation, 0f);
    }
}
