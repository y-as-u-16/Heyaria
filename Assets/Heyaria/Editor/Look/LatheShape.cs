using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>断面を縦の軸のまわりに回した形。鉢やランプのかさに使う。</summary>
    internal static class LatheShape
    {
        private const int DefaultSides = 20;

        /// <param name="draft">足す先。</param>
        /// <param name="slot">マテリアルの番号。</param>
        /// <param name="patternSize">模様の画像 1 枚分の長さ。</param>
        /// <param name="foot">軸の足元の位置。</param>
        /// <param name="profile">断面。x が軸からの距離、y が高さ。外側の面が見えるように、下から上へ渡す。</param>
        /// <param name="sides">一周の分け方。近くで見る大きなものほど細かくする。</param>
        public static void AddTo(MeshDraft draft, int slot, float patternSize, Vector3 foot, IReadOnlyList<Vector2> profile, int sides = DefaultSides)
        {
            for (var i = 0; i < profile.Count - 1; i++) AddBand(draft, slot, patternSize, foot, profile[i], profile[i + 1], sides);
        }

        private static void AddBand(MeshDraft draft, int slot, float patternSize, Vector3 foot, Vector2 from, Vector2 to, int sides)
        {
            var along = (to - from).normalized;
            var first = -1;
            for (var side = 0; side <= sides; side++)
            {
                var angle = 2f * Mathf.PI * side / sides;
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var normal = outward * along.y + Vector3.down * along.x;
                var lower = draft.AddVertex(foot + outward * from.x + Vector3.up * from.y, normal, new Vector2(angle * from.x, from.y) / patternSize);
                draft.AddVertex(foot + outward * to.x + Vector3.up * to.y, normal, new Vector2(angle * to.x, to.y) / patternSize);
                if (first < 0) first = lower;
            }

            for (var side = 0; side < sides; side++)
            {
                var a = first + side * 2;
                draft.AddQuad(slot, a, a + 1, a + 3, a + 2);
            }
        }
    }
}
