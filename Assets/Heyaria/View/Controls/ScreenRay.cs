using UnityEngine;

namespace Heyaria.View
{
    /// <summary>画面の場所から、カメラの奥へ伸びる線を求める。</summary>
    internal static class ScreenRay
    {
        /// <param name="position">画面の場所。左下が (0, 0)。</param>
        /// <param name="screen">画面の大きさ。</param>
        /// <param name="fieldOfView">縦の画角（度）。</param>
        /// <param name="origin">カメラの位置。</param>
        /// <param name="rotation">カメラの向き。</param>
        public static Ray At(Vector2 position, Vector2 screen, float fieldOfView, Vector3 origin, Quaternion rotation)
        {
            // 画面の上端の、奥行き 1 あたりのずれ
            var slope = Mathf.Tan(fieldOfView * Mathf.Deg2Rad / 2f);
            var x = (position.x / screen.x * 2f - 1f) * slope * screen.x / screen.y;
            var y = (position.y / screen.y * 2f - 1f) * slope;
            return new Ray(origin, rotation * new Vector3(x, y, 1f));
        }
    }
}
