using System.Collections.Generic;
using Heyaria.View;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>素材の模様。Poly Haven のテクスチャを、好きな色に染めて使う。</summary>
    internal sealed class LookPattern
    {
        public static readonly LookPattern Plain = new LookPattern(null, Color.white, 1f);
        public static readonly LookPattern Cloth = new LookPattern("terlenka", new Color32(0xC6, 0xAE, 0x9A, 0xFF), 1.6f);
        public static readonly LookPattern Wood = new LookPattern("oak_veneer_01", new Color32(0xA1, 0x7E, 0x58, 0xFF), 4.5f);
        public static readonly LookPattern Floor = new LookPattern("laminate_floor_02", new Color32(0x9B, 0x80, 0x63, 0xFF), 4.25f);
        public static readonly LookPattern Wall = new LookPattern("beige_wall_001", new Color32(0x9D, 0x8B, 0x77, 0xFF), 7.5f);

        private LookPattern(string texture, Color average, float size)
        {
            Texture = texture;
            Average = average;
            Size = size;
        }

        /// <summary>テクスチャの名前。無地なら null。</summary>
        public string Texture { get; }

        /// <summary>画像の平均の色。無地なら白。</summary>
        public Color Average { get; }

        /// <summary>画像 1 枚分の長さ（マス）。</summary>
        public float Size { get; }
    }

    /// <summary>部屋と家具のマテリアルの一覧。色と質感はここで調整する。</summary>
    internal sealed class LookMaterial
    {
        public static readonly LookMaterial Floor = new LookMaterial("Floor", LookPattern.Floor, new Color32(0xC2, 0xA4, 0x82, 0xFF), 0.35f);
        public static readonly LookMaterial Wall = new LookMaterial("Wall", LookPattern.Wall, new Color32(0xE9, 0xE6, 0xE0, 0xFF), 0.05f);
        public static readonly LookMaterial WindowFrame = new LookMaterial("Window Frame", LookPattern.Plain, new Color32(0xEC, 0xEA, 0xE6, 0xFF), 0.3f);
        public static readonly LookMaterial Doormat = new LookMaterial("Doormat", LookPattern.Cloth, new Color32(0x7C, 0x78, 0x72, 0xFF), 0.05f);
        public static readonly LookMaterial BedCover = new LookMaterial("Bed Cover", LookPattern.Cloth, new Color32(0x9F, 0xA8, 0x92, 0xFF), 0.05f);
        public static readonly LookMaterial Sheet = new LookMaterial("Sheet", LookPattern.Cloth, new Color32(0xEC, 0xE8, 0xE1, 0xFF), 0.05f);
        public static readonly LookMaterial SofaCloth = new LookMaterial("Sofa Cloth", LookPattern.Cloth, new Color32(0xD8, 0xCD, 0xBC, 0xFF), 0.05f);
        public static readonly LookMaterial Wood = new LookMaterial("Wood", LookPattern.Wood, new Color32(0xB9, 0x92, 0x68, 0xFF), 0.3f);
        public static readonly LookMaterial TableWood = new LookMaterial("Table Wood", LookPattern.Wood, new Color32(0xC4, 0xA0, 0x78, 0xFF), 0.35f);
        public static readonly LookMaterial FridgePaint = new LookMaterial("Fridge Paint", LookPattern.Plain, new Color32(0xE4, 0xE2, 0xDC, 0xFF), 0.6f);
        public static readonly LookMaterial Metal = new LookMaterial("Metal", LookPattern.Plain, new Color32(0x45, 0x42, 0x3E, 0xFF), 0.5f);
        public static readonly LookMaterial RugCloth = new LookMaterial("Rug Cloth", LookPattern.Cloth, new Color32(0xD8, 0xCD, 0xBC, 0xFF), 0.05f);
        public static readonly LookMaterial PlantPot = new LookMaterial("Plant Pot", LookPattern.Plain, new Color32(0xE4, 0xE2, 0xDC, 0xFF), 0.4f);
        public static readonly LookMaterial Leaf = new LookMaterial("Leaf", LookPattern.Plain, new Color32(0x6E, 0x8A, 0x5C, 0xFF), 0.35f);
        public static readonly LookMaterial LampShade = new LookMaterial("Lamp Shade", LookPattern.Cloth, new Color32(0xE4, 0xE2, 0xDC, 0xFF), 0.05f);
        public static readonly LookMaterial CushionCloth = new LookMaterial("Cushion Cloth", LookPattern.Cloth, new Color32(0xC9, 0xA4, 0x5C, 0xFF), 0.05f);

        private LookMaterial(string name, LookPattern pattern, Color color, float smoothness)
        {
            Name = name;
            Pattern = pattern;
            Tint = PatternTint.For(color, pattern.Average);
            Smoothness = smoothness;
        }

        public static IEnumerable<LookMaterial> All => new[] { Floor, Wall, WindowFrame, Doormat, BedCover, Sheet, SofaCloth, Wood, TableWood, FridgePaint, Metal, RugCloth, PlantPot, Leaf, LampShade, CushionCloth };

        public string Name { get; }

        public LookPattern Pattern { get; }

        public Color Tint { get; }

        public float Smoothness { get; }
    }
}
