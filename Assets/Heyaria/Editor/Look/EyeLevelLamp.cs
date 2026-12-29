using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>天井に付ける、縁の丸い照明。</summary>
    internal readonly struct EyeLevelLamp
    {
        private const int Sides = 36;
        private const int Rings = 7;

        // 2 で楕円、大きくするほど平たい円盤に近づく
        private const float Fullness = 2.7f;

        private const float Flatness = 0.36f;
        private const float LargeRadius = 0.38f;
        private const float SmallRadius = 0.23f;

        // 光る面の広さで割って強さにするので、照明の大きさを変えても部屋の明るさは変わらない
        private const float LargeOutput = 0.56f;
        private const float SmallOutput = 0.32f;

        private EyeLevelLamp(float x, float y, bool isLarge)
        {
            Center = new Vector3(x, EyeLevelMeshes.CeilingHeight, -y);
            Radius = isLarge ? LargeRadius : SmallRadius;
            Boost = (isLarge ? LargeOutput : SmallOutput) / (Radius * Radius);
        }

        /// <summary>1ldk-a の照明。寝室、リビング、ダイニング、廊下、玄関の順。</summary>
        public static IReadOnlyList<EyeLevelLamp> All { get; } = new[]
        {
            new EyeLevelLamp(4.5f, 4f, true),
            new EyeLevelLamp(12f, 4f, true),
            new EyeLevelLamp(11f, 9.5f, true),
            new EyeLevelLamp(4f, 9.5f, false),
            new EyeLevelLamp(3.5f, 12.3f, false),
        };

        /// <summary>天井に接する面の中心。</summary>
        public Vector3 Center { get; }

        public float Radius { get; }

        /// <summary>天井から下へ出る厚み。</summary>
        public float Thickness => Radius * Flatness;

        /// <summary>光の強さに掛ける倍率。</summary>
        public float Boost { get; }

        /// <summary>模様の縦の位置は、真下の中心が 0、天井に接する縁が 1。明るさの濃淡を貼るのに使う。</summary>
        public void AddTo(MeshDraft draft)
        {
            var first = draft.VertexCount;
            for (var ring = 0; ring <= Rings; ring++)
            {
                var along = (float)ring / Rings;
                var angle = along * Mathf.PI / 2f;
                var radius = Radius * Mathf.Pow(Mathf.Sin(angle), 2f / Fullness);
                var drop = Thickness * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(angle)), 2f / Fullness);
                for (var side = 0; side <= Sides; side++)
                {
                    var turn = 2f * Mathf.PI * side / Sides;
                    var outward = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                    var normal = (outward * Mathf.Sin(angle) + Vector3.down * Mathf.Cos(angle)).normalized;
                    draft.AddVertex(Center + outward * radius + Vector3.down * drop, normal, new Vector2((float)side / Sides, along));
                }
            }

            const int row = Sides + 1;
            for (var ring = 0; ring < Rings; ring++)
            {
                for (var side = 0; side < Sides; side++)
                {
                    var a = first + ring * row + side;
                    draft.AddQuad(0, a, a + row, a + row + 1, a + 1);
                }
            }
        }
    }
}
