using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>断面を軸のまわりに回した、丸い形。</summary>
    internal static class RoundShape
    {
        private const int Sides = 20;
        private const int CapSteps = 6;

        /// <summary>半径 1 の球。</summary>
        public static Mesh Ball() => Turn(Enumerable.Range(0, CapSteps * 2 + 1).Select(i => Around(1f, 0f, (float)i / CapSteps - 1f)));

        /// <summary>両はしが丸い棒。太い側の中心が原点で、下へ伸びる。</summary>
        public static Mesh Limb(float length, float top, float bottom)
        {
            var lower = Enumerable.Range(0, CapSteps + 1).Select(i => Around(bottom, -length, (float)i / CapSteps - 1f));
            return Turn(lower.Concat(Enumerable.Range(0, CapSteps + 1).Select(i => Around(top, 0f, (float)i / CapSteps))));
        }

        /// <param name="profile">断面。x が軸からの距離、y が高さ。外側の面が見えるように、下から上へ渡す。</param>
        public static Mesh Turn(IEnumerable<Vector2> profile)
        {
            var rings = profile.ToList();
            var vertices = rings.SelectMany(ring => Enumerable.Range(0, Sides).Select(side => OnRing(ring, side))).ToArray();
            var triangles = Enumerable.Range(0, rings.Count - 1).SelectMany(ring => Enumerable.Range(0, Sides).SelectMany(side => Band(ring, side))).ToArray();
            var mesh = new Mesh { name = "Round", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 OnRing(Vector2 ring, int side)
        {
            var angle = 2f * Mathf.PI * side / Sides;
            return new Vector3(Mathf.Cos(angle) * ring.x, ring.y, Mathf.Sin(angle) * ring.x);
        }

        private static IEnumerable<int> Band(int ring, int side)
        {
            var next = (side + 1) % Sides;
            int a = ring * Sides + side, b = a + Sides, c = (ring + 1) * Sides + next, d = ring * Sides + next;
            return new[] { a, b, c, a, c, d };
        }

        /// <param name="radius">半径。</param>
        /// <param name="height">中心の高さ。</param>
        /// <param name="turn">-1 が真下、0 が真横、1 が真上。</param>
        private static Vector2 Around(float radius, float height, float turn)
        {
            // 先を完全に閉じると面の向きが決まらないので、わずかに残す
            var angle = Mathf.Clamp(turn, -0.99f, 0.99f) * Mathf.PI / 2f;
            return new Vector2(Mathf.Cos(angle) * radius, height + Mathf.Sin(angle) * radius);
        }
    }
}
