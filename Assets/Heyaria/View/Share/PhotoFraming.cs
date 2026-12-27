using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>書き出す画像の構図。範囲の計算は、画面の視点（<see cref="OrbitCamera"/>）でも使う。</summary>
    public static class PhotoFraming
    {
        private const int CornerCount = 8;

        /// <summary>写すものが <paramref name="area"/> にちょうど収まり、余った向きではほぼ真ん中に来るカメラの位置。</summary>
        /// <param name="parts">写すもの。</param>
        /// <param name="rotation">カメラの向き。</param>
        /// <param name="area">写す場所。<see cref="SlopesOf"/> で求める。</param>
        public static Vector3 PositionFor(IEnumerable<Bounds> parts, Quaternion rotation, Rect area)
        {
            var toCamera = Quaternion.Inverse(rotation);
            var points = parts.SelectMany(Corners).Select(corner => toCamera * corner).ToList();
            // 奥行き 0 の面で、範囲のそれぞれの端に触れる線がどこを通るか
            var right = points.Max(point => point.x - area.xMax * point.z);
            var left = points.Min(point => point.x - area.xMin * point.z);
            var top = points.Max(point => point.y - area.yMax * point.z);
            var bottom = points.Min(point => point.y - area.yMin * point.z);
            var retreat = Mathf.Max((right - left) / area.width, (top - bottom) / area.height);
            return rotation * new Vector3((right + left) / 2f - area.center.x * retreat, (top + bottom) / 2f - area.center.y * retreat, -retreat);
        }

        /// <summary>画像や画面の中の範囲を、その中央から測った、奥行き 1 あたりのずれに直す。</summary>
        /// <param name="pixels">画像や画面の中の範囲。左下が (0, 0)。</param>
        /// <param name="image">画像や画面の大きさ。</param>
        /// <param name="fieldOfView">縦の画角（度）。</param>
        public static Rect SlopesOf(Rect pixels, Vector2 image, float fieldOfView)
        {
            var slopePerPixel = Mathf.Tan(fieldOfView * Mathf.Deg2Rad / 2f) / (image.y / 2f);
            return new Rect((pixels.position - image / 2f) * slopePerPixel, pixels.size * slopePerPixel);
        }

        private static IEnumerable<Vector3> Corners(Bounds bounds)
        {
            return Enumerable.Range(0, CornerCount).Select(corner =>
            {
                var side = new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f);
                return bounds.center + Vector3.Scale(bounds.extents, side);
            });
        }
    }
}
