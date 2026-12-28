using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>クッションの表と裏の縁を一周する、縫い目の細いひも。<see cref="RoundedBox"/> の角の丸みに沿わせる。</summary>
    internal readonly struct CushionPiping
    {
        private const float Thickness = 0.017f;
        private const int Sides = 5;
        private const int CornerSteps = 3;

        // 角の丸みの、ちょうど中ほど
        private const float OnCorner = 0.7071f;

        private readonly Vector3 center;
        private readonly Vector3 half;
        private readonly float radius;
        private readonly Quaternion rotation;

        /// <param name="center">クッションの中心。</param>
        /// <param name="size">クッションの大きさ。</param>
        /// <param name="radius">クッションの角の丸み。</param>
        /// <param name="tilt">クッションの X 軸まわりの傾き（度）。</param>
        public CushionPiping(Vector3 center, Vector3 size, float radius, float tilt)
        {
            this.center = center;
            half = size / 2f;
            this.radius = radius;
            rotation = Quaternion.Euler(tilt, 0f, 0f);
        }

        public void AddTo(MeshDraft draft, int slot, float patternSize)
        {
            foreach (var side in new[] { -1f, 1f }) AddLoop(draft, slot, patternSize, side * (half.y - radius * (1f - OnCorner)));
        }

        private void AddLoop(MeshDraft draft, int slot, float patternSize, float height)
        {
            var path = Path(height);
            var first = -1;
            var length = 0f;
            for (var i = 0; i <= path.Count; i++)
            {
                var (point, outward) = path[i % path.Count];
                if (i > 0) length += Vector3.Distance(point, path[i - 1].Point);
                for (var side = 0; side <= Sides; side++)
                {
                    var angle = 2f * Mathf.PI * side / Sides;
                    var normal = outward * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
                    var uv = new Vector2(length, angle * Thickness) / patternSize;
                    var index = draft.AddVertex(center + rotation * (point + normal * Thickness), rotation * normal, uv);
                    if (first < 0) first = index;
                }
            }

            const int ring = Sides + 1;
            for (var i = 0; i < path.Count; i++)
            {
                for (var side = 0; side < Sides; side++)
                {
                    var a = first + i * ring + side;
                    draft.AddQuad(slot, a, a + 1, a + ring + 1, a + ring);
                }
            }
        }

        /// <summary>角の丸い四角を一周する点と、その外向き。</summary>
        private List<(Vector3 Point, Vector3 Outward)> Path(float height)
        {
            var path = new List<(Vector3, Vector3)>();
            for (var corner = 0; corner < 4; corner++)
            {
                var middle = (corner + 0.5f) * Mathf.PI / 2f;
                var pivot = new Vector3(Mathf.Sign(Mathf.Cos(middle)) * (half.x - radius), height, Mathf.Sign(Mathf.Sin(middle)) * (half.z - radius));
                for (var step = 0; step <= CornerSteps; step++)
                {
                    var angle = (corner + (float)step / CornerSteps) * Mathf.PI / 2f;
                    var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    path.Add((pivot + outward * (radius * OnCorner), outward));
                }
            }

            return path;
        }
    }
}
