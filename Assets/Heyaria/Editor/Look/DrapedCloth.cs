using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>
    /// 台に掛けて、縁から垂らした 1 枚の布。上の面にはしわ、垂れた所には下ほど深いひだが付く。
    /// しわは場所だけで決まるので、重ねた布どうしは高さを少し変えるだけで突き抜けない。
    /// </summary>
    internal sealed class DrapedCloth
    {
        private const float GridStep = 0.15f;
        private const float RowStep = 0.16f;
        private const int CornerSteps = 2;
        private const float HemTuck = 0.05f;
        private const float HemWave = 0.035f;

        // 縁からこの深さまでに、ひだが付ききる
        private const float FoldGrowth = 0.4f;

        /// <summary>頭側（X の負の側）の端。</summary>
        public float Head { get; set; }

        /// <summary>足元（X の正の側）の端。</summary>
        public float Foot { get; set; }

        /// <summary>手前（Z の負の側）の端。</summary>
        public float Front { get; set; }

        /// <summary>奥（Z の正の側）の端。</summary>
        public float Back { get; set; }

        /// <summary>上の面の高さ。</summary>
        public float Top { get; set; }

        /// <summary>手前と奥の縁の丸み。</summary>
        public float Radius => 0.13f;

        /// <summary>頭側と足元の縁の丸み。小さくすると、薄い布の端に見える。</summary>
        public float EndRadius { get; set; } = 0.13f;

        /// <summary>手前に垂らす長さ。どの側も、縁の丸みより短くはならない。</summary>
        public float FrontDrop { get; set; }

        public float BackDrop { get; set; }

        public float FootDrop { get; set; }

        /// <summary>手前と奥の間の、中央のふくらみ。</summary>
        public float Puff { get; set; }

        /// <summary>しわの高さ。</summary>
        public float Wrinkle { get; set; }

        /// <summary>垂れた所のひだが、外と内へ出る幅。</summary>
        public float Fold { get; set; }

        private Vector3 Center => new Vector3((Head + Foot) / 2f, Top - Radius, (Front + Back) / 2f);

        private Vector3 Half => new Vector3((Foot - Head) / 2f, Radius, (Back - Front) / 2f);

        private Vector3 Radii => new Vector3(EndRadius, Radius, Radius);

        public void AddTo(MeshDraft draft, int slot, float patternSize)
        {
            var first = draft.VertexCount;
            var (xs, zs) = (Steps(Half.x, EndRadius), Steps(Half.z, Radius));
            AddFace(draft, slot, zs, xs, true, (z, x) => Place(new Vector3(x, Radius, z), 1, false, patternSize));
            foreach (var (side, drop) in new[] { (-1f, 0f), (1f, FootDrop) })
            {
                AddFace(draft, slot, Rows(drop), zs, side > 0f, (row, z) => Place(new Vector3(side * Half.x, row.Height, z), 0, row.IsTucked, patternSize));
            }

            foreach (var (side, drop) in new[] { (-1f, FrontDrop), (1f, BackDrop) })
            {
                AddFace(draft, slot, xs, Rows(drop), side > 0f, (x, row) => Place(new Vector3(x, row.Height, side * Half.z), 2, row.IsTucked, patternSize));
            }

            draft.SmoothNormals(first);
        }

        private static void AddFace<TU, TV>(MeshDraft draft, int slot, IReadOnlyList<TU> us, IReadOnlyList<TV> vs, bool isPositive, Func<TU, TV, (Vector3 Point, Vector2 Pattern)> place)
        {
            var first = draft.VertexCount;
            foreach (var v in vs)
            {
                foreach (var u in us)
                {
                    var (point, pattern) = place(u, v);
                    draft.AddVertex(point, Vector3.up, pattern);
                }
            }

            for (var j = 0; j < vs.Count - 1; j++)
            {
                for (var i = 0; i < us.Count - 1; i++)
                {
                    var a = first + j * us.Count + i;
                    var d = a + us.Count;
                    if (isPositive) draft.AddQuad(slot, a, a + 1, d + 1, d);
                    else draft.AddQuad(slot, a, d, d + 1, a + 1);
                }
            }
        }

        /// <param name="onBox">角ばった箱の面の上の点。縁の丸みの下端の高さを 0 とする。</param>
        /// <param name="axis">面の向き。0 は頭側と足元、1 は上、2 は手前と奥。</param>
        /// <param name="isTucked">裾の内側へ折り返した所か。</param>
        /// <param name="patternSize">模様の画像 1 枚分の長さ。</param>
        private (Vector3 Point, Vector2 Pattern) Place(Vector3 onBox, int axis, bool isTucked, float patternSize)
        {
            var (half, radii) = (Half, Radii);
            var inner = new Vector3(ClampInside(onBox.x, half.x - radii.x), Mathf.Min(onBox.y, 0f), ClampInside(onBox.z, half.z - radii.z));
            var corner = new Vector3((onBox.x - inner.x) / radii.x, (onBox.y - inner.y) / radii.y, (onBox.z - inner.z) / radii.z);
            var normal = corner.normalized;
            var point = Center + inner + Vector3.Scale(normal, radii);

            var hanging = -inner.y;
            var along = point.x - point.z;
            var fold = Mathf.SmoothStep(0f, 1f, hanging / FoldGrowth);
            var outward = new Vector3(normal.x, 0f, normal.z);
            point += outward * (Fold * fold * FoldAt(along) - (isTucked ? HemTuck : 0f));
            point.y += HemWave * fold * (Mathf.PerlinNoise(along * 0.9f + 40.3f, 7.7f) - 0.5f) * 2f;

            var fromMiddle = (point.z - Center.z) / half.z;
            point.y += normal.y * (Puff * (1f - fromMiddle * fromMiddle) + Wrinkle * WrinkleAt(point.x, point.z));
            return (point, Unfold(inner, corner, radii, hanging, axis) / patternSize);
        }

        /// <summary>布を平らに広げたときの位置。垂れた所でも織り目が伸びない。</summary>
        private static Vector2 Unfold(Vector3 inner, Vector3 corner, Vector3 radii, float hanging, int axis)
        {
            float Down(float side, float radius) => Mathf.Sign(side) * (radius * (Mathf.PI / 2f - Mathf.Atan(corner.y)) + hanging);
            var x = axis == 0 ? Down(corner.x, radii.x) : radii.x * Mathf.Atan(corner.x);
            var z = axis == 2 ? Down(corner.z, radii.z) : radii.z * Mathf.Atan(corner.z);
            return new Vector2(inner.x + x, inner.z + z);
        }

        /// <summary>下から上へ、横の面を分ける高さ。いちばん下は、裾の内側への折り返し。</summary>
        private IReadOnlyList<(float Height, bool IsTucked)> Rows(float drop)
        {
            var straight = Mathf.Max(0f, drop - Radius);
            var count = Mathf.CeilToInt(straight / RowStep);
            var rows = new List<(float, bool)> { (-straight, true) };
            rows.AddRange(Enumerable.Range(0, count).Select(i => (-straight * (count - i) / count, false)));
            rows.AddRange(Enumerable.Range(0, CornerSteps + 1).Select(i => (Radius * CornerAt(i), false)));
            return rows;
        }

        private static IReadOnlyList<float> Steps(float half, float radius)
        {
            var straight = half - radius;
            var count = Mathf.Max(1, Mathf.CeilToInt(2f * straight / GridStep));
            var corners = Enumerable.Range(1, CornerSteps).Select(i => straight + radius * CornerAt(i)).ToList();
            return corners.Select(step => -step).Reverse()
                .Concat(Enumerable.Range(0, count + 1).Select(i => Mathf.Lerp(-straight, straight, (float)i / count)))
                .Concat(corners).ToList();
        }

        private static float CornerAt(int step) => Mathf.Tan(Mathf.PI / 4f * step / CornerSteps);

        private static float ClampInside(float value, float limit) => Mathf.Clamp(value, -limit, limit);

        /// <summary>幅も深さもそろわないひだ。-1 から 1。</summary>
        private static float FoldAt(float along)
        {
            var phase = 2f * Mathf.PI * along * 1.3f + 5f * Mathf.PerlinNoise(along * 0.55f + 12.1f, 3.3f);
            return Mathf.Sin(phase) * Mathf.Lerp(0.45f, 1f, Mathf.PerlinNoise(along * 0.8f + 25.4f, 9.1f));
        }

        /// <summary>なだらかな起伏に、斜めに引かれた細いしわを重ねる。およそ -0.5 から 1。</summary>
        private static float WrinkleAt(float x, float z)
        {
            var soft = Mathf.PerlinNoise(x * 0.85f + 31.7f, z * 0.95f + 17.3f) - 0.5f;
            return soft + 0.55f * CreaseAt(x, z, 28f, 5.3f) + 0.4f * CreaseAt(x, z, -52f, 61.9f) - 0.15f;
        }

        private static float CreaseAt(float x, float z, float direction, float seed)
        {
            var turn = direction * Mathf.Deg2Rad;
            var across = x * Mathf.Sin(turn) + z * Mathf.Cos(turn);
            var length = x * Mathf.Cos(turn) - z * Mathf.Sin(turn);
            var ridge = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(across * 1.5f + seed, length * 0.4f + seed) - 1f);
            return ridge * ridge * ridge * ridge;
        }
    }
}
