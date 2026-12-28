using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>天井に付ける丸い照明。</summary>
    internal readonly struct EyeLevelLamp
    {
        public const float Thickness = 0.22f;

        private const int Sides = 48;

        private const float LargeRadius = 0.75f;
        private const float SmallRadius = 0.4f;

        // 光る面が小さいと同じ強さでは暗いので、小さい照明ほど強くする
        private const float SmallBoost = 2f;

        private EyeLevelLamp(float x, float y, bool isLarge)
        {
            Center = new Vector3(x, EyeLevelMeshes.CeilingHeight, -y);
            Radius = isLarge ? LargeRadius : SmallRadius;
            Boost = isLarge ? 1f : SmallBoost;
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

        /// <summary>光の強さに掛ける倍率。</summary>
        public float Boost { get; }

        public void AddTo(MeshDraft draft)
        {
            var bottom = Center.y - Thickness;
            var profile = new[]
            {
                new Vector2(0f, bottom),
                new Vector2(Radius * 0.85f, bottom + 0.02f),
                new Vector2(Radius, bottom + 0.1f),
                new Vector2(Radius, Center.y),
            };
            LatheShape.AddTo(draft, 0, 1f, new Vector3(Center.x, 0f, Center.z), profile, Sides);
        }
    }
}
