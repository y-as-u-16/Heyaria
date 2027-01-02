using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>住む人の顔が見えるカメラの向きを選ぶ。</summary>
    internal static class FaceAngle
    {
        // この角度まで横に回っても、顔の半分は見える
        private static readonly float[] Turns = { 0f, 35f, -35f, 65f, -65f };
        private const float Step = 0.5f;
        // 背の高い家具が顔にかぶさる、床の上の近さ
        private const float ShadeLength = 3.5f;

        /// <param name="layout">部屋の配置。</param>
        /// <param name="middle">体の真ん中。</param>
        /// <param name="front">顔の向き。</param>
        /// <param name="seat">座るか眠る家具。無ければ null。</param>
        /// <returns>カメラの左右の向き（度）。正面が家具でふさがっていれば、斜めから見る。</returns>
        public static float YawFor(RoomLayout layout, Vector3 middle, Vector3 front, PlacedFurniture seat)
        {
            var turn = Turns.Cast<float?>().FirstOrDefault(candidate => IsClear(layout, middle, Quaternion.Euler(0f, candidate.Value, 0f) * front, seat)) ?? 0f;
            return Quaternion.LookRotation(-front, Vector3.up).eulerAngles.y + turn;
        }

        private static bool IsClear(RoomLayout layout, Vector3 middle, Vector3 toCamera, PlacedFurniture seat)
        {
            var tall = layout.Placements.Where(item => item.Furniture.IsTall && item.Id != seat?.Id).ToList();
            for (var distance = Step; distance <= ShadeLength; distance += Step)
            {
                var cell = BoardSpace.ToCell(middle + toCamera * distance);
                if (tall.Any(item => item.Footprint.Contains(cell))) return false;
            }

            return true;
        }
    }
}
