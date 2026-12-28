using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>角の丸い箱。家具の多くはこの形の組み合わせで作る。</summary>
    internal readonly struct RoundedBox
    {
        public const int DefaultLeastSteps = 6;

        private const float LargeRadius = 0.07f;
        private const float HugeRadius = 0.2f;
        private const float WrinkleStep = 0.22f;

        private readonly Vector3 center;
        private readonly Vector3 size;
        private readonly float radius;
        private readonly float puff;
        private readonly float wrinkle;
        private readonly int leastSteps;
        private readonly Quaternion rotation;

        /// <param name="center">箱の中心。</param>
        /// <param name="size">箱の大きさ。</param>
        /// <param name="radius">角の丸み。</param>
        /// <param name="puff">クッションのように、上下の面の中央をふくらませる高さ。</param>
        /// <param name="tilt">X 軸まわりの傾き（度）。</param>
        /// <param name="wrinkle">布のしわの高さ。</param>
        /// <param name="leastSteps">ふくらみやしわを付ける面を、最低いくつに分けるか。1 まで減らすと、薄い向きの細かすぎる面を省ける。</param>
        public RoundedBox(Vector3 center, Vector3 size, float radius, float puff = 0f, float tilt = 0f, float wrinkle = 0f, int leastSteps = DefaultLeastSteps)
        {
            this.center = center;
            this.size = size;
            this.radius = Mathf.Min(radius, Mathf.Min(size.x, size.y, size.z) / 2f);
            this.puff = puff;
            this.wrinkle = wrinkle;
            this.leastSteps = leastSteps;
            rotation = Quaternion.Euler(tilt, 0f, 0f);
        }

        /// <param name="draft">足す先。</param>
        /// <param name="slot">マテリアルの番号。</param>
        /// <param name="patternSize">模様の画像 1 枚分の長さ。</param>
        public void AddTo(MeshDraft draft, int slot, float patternSize)
        {
            var firstVertex = -1;
            for (var axis = 0; axis < 3; axis++)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    var first = AddFace(draft, slot, patternSize, axis, side);
                    if (firstVertex < 0) firstVertex = first;
                }
            }

            if (puff > 0f || wrinkle > 0f) draft.SmoothNormals(firstVertex);
        }

        private int AddFace(MeshDraft draft, int slot, float patternSize, int axis, float side)
        {
            var u = (axis + 1) % 3;
            var v = (axis + 2) % 3;
            var us = Steps(size[u]);
            var vs = Steps(size[v]);
            // 木目は画像の縦方向に走っているので、部材の長い向きに合わせる
            var isGrainAlongU = size[u] > size[v];
            var offset = new Vector2(center.x * 0.37f + center.z * 0.61f, center.y * 0.53f + center.x * 0.29f);
            var first = -1;
            foreach (var pv in vs)
            {
                foreach (var pu in us)
                {
                    var onCube = Vector3.zero;
                    onCube[axis] = side * size[axis] / 2f;
                    onCube[u] = pu;
                    onCube[v] = pv;
                    var (position, normal) = Shape(onCube);
                    var uv = (isGrainAlongU ? new Vector2(pv, pu) : new Vector2(pu, pv)) / patternSize + offset;
                    var index = draft.AddVertex(center + rotation * position, rotation * normal, uv);
                    if (first < 0) first = index;
                }
            }

            for (var j = 0; j < vs.Length - 1; j++)
            {
                for (var i = 0; i < us.Length - 1; i++)
                {
                    var a = first + j * us.Length + i;
                    var b = a + 1;
                    var c = b + us.Length;
                    var d = a + us.Length;
                    if (side > 0f) draft.AddQuad(slot, a, b, c, d);
                    else draft.AddQuad(slot, a, d, c, b);
                }
            }

            return first;
        }

        private (Vector3 Position, Vector3 Normal) Shape(Vector3 onCube)
        {
            var half = size / 2f;
            var inner = onCube;
            for (var axis = 0; axis < 3; axis++) inner[axis] = Mathf.Clamp(onCube[axis], radius - half[axis], half[axis] - radius);
            var normal = (onCube - inner).normalized;
            var position = inner + normal * radius;
            var fromEdge = (1f - Square(position.x / half.x)) * (1f - Square(position.z / half.z));
            position.y += puff * fromEdge * (position.y / half.y);
            position += normal * (wrinkle * WrinkleAt(center + position));
            return (position, normal);
        }

        /// <summary>面を分ける位置。角の丸みの所だけ細かくする。</summary>
        private float[] Steps(float length)
        {
            var straight = length / 2f - radius;
            var steps = new List<float>();
            for (var i = CornerSteps; i > 0; i--) steps.Add(-straight - radius * Mathf.Tan(Mathf.PI / 4f * i / CornerSteps));
            var middles = wrinkle > 0f ? Mathf.Max(leastSteps, Mathf.CeilToInt(2f * straight / WrinkleStep)) : puff > 0f ? leastSteps : 1;
            if (straight > 0.0001f) steps.AddRange(Enumerable.Range(0, middles + 1).Select(i => Mathf.Lerp(-straight, straight, (float)i / middles)));
            else steps.Add(0f);
            for (var i = 1; i <= CornerSteps; i++) steps.Add(straight + radius * Mathf.Tan(Mathf.PI / 4f * i / CornerSteps));
            return steps.ToArray();
        }

        /// <summary>小さい丸みは画面で見分けがつかないので、面を減らす。</summary>
        private int CornerSteps => radius >= HugeRadius ? 5 : radius >= LargeRadius ? 2 : 1;

        /// <summary>細長い山と谷。位置だけで決まるので、隣の面とのつなぎ目がずれない。</summary>
        private static float WrinkleAt(Vector3 p)
        {
            var ridge = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(p.x * 1.1f + p.z * 0.9f + 31.7f, p.z * 0.5f - p.x * 0.35f + p.y * 0.8f + 17.3f) - 1f);
            var soft = Mathf.PerlinNoise(p.x * 2.3f + 5.1f, p.z * 2.3f + p.y * 1.7f + 9.4f);
            return Square(Mathf.Clamp01(ridge)) * 0.7f + soft * 0.3f - 0.5f;
        }

        private static float Square(float value) => value * value;
    }
}
