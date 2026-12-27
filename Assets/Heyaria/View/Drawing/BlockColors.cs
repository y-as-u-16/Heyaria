using UnityEngine;

namespace Heyaria.View
{
    /// <summary>試作の箱の色。赤は「置けない・通れない」だけに使う。</summary>
    internal static class BlockColors
    {
        public static readonly Color Problem = new Color(0.86f, 0.12f, 0.12f);
        public static readonly Color Floor = new Color(0.80f, 0.74f, 0.64f);
        public static readonly Color FloorUnderBeam = new Color(0.66f, 0.60f, 0.52f);
        public static readonly Color Wall = new Color(0.62f, 0.62f, 0.63f);
        public static readonly Color Entrance = new Color(0.45f, 0.47f, 0.50f);
        public static readonly Color Goal = new Color(0.45f, 0.75f, 0.92f);
        public static readonly Color FurnitureFront = new Color(0.98f, 0.97f, 0.93f);

        private static readonly Color[] FurniturePalette =
        {
            new Color(0.29f, 0.45f, 0.62f),
            new Color(0.38f, 0.56f, 0.42f),
            new Color(0.78f, 0.60f, 0.26f),
            new Color(0.50f, 0.42f, 0.62f),
            new Color(0.27f, 0.55f, 0.56f),
            new Color(0.48f, 0.37f, 0.29f),
        };

        public static Color OfFurniture(int index) => FurniturePalette[index % FurniturePalette.Length];
    }
}
