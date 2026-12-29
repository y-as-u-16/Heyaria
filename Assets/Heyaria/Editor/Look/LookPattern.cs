using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>素材の模様。Poly Haven のテクスチャを、好きな色に染めて使う。</summary>
    internal sealed class LookPattern
    {
        /// <summary>床の画像 1 枚分の長さ。部屋のメッシュを雰囲気どうしで共有するので、どの床もこの長さで貼る。</summary>
        public const float FloorSize = 4.25f;

        /// <summary>壁の画像 1 枚分の長さ。</summary>
        public const float WallSize = 7.5f;

        private const float ClothSize = 1.6f;
        private const float LinenSize = 0.9f;
        private const float WoodSize = 4.5f;

        public static readonly LookPattern Plain = new LookPattern(null, Color.white, 1f);
        public static readonly LookPattern Terlenka = new LookPattern("terlenka", new Color32(0xC6, 0xAE, 0x9A, 0xFF), ClothSize);
        public static readonly LookPattern OakVeneer = new LookPattern("oak_veneer_01", new Color32(0xA1, 0x7E, 0x58, 0xFF), WoodSize);
        public static readonly LookPattern LaminateFloor = new LookPattern("laminate_floor_02", new Color32(0x9B, 0x80, 0x63, 0xFF), FloorSize);
        public static readonly LookPattern BeigeWall = new LookPattern("beige_wall_001", new Color32(0x9D, 0x8B, 0x77, 0xFF), WallSize);
        public static readonly LookPattern JoggingMelange = new LookPattern("jogging_melange", new Color32(0xB2, 0xAF, 0xA8, 0xFF), ClothSize);
        public static readonly LookPattern BlackOak = new LookPattern("black_oak_veneer", new Color32(0x6B, 0x61, 0x56, 0xFF), WoodSize);
        public static readonly LookPattern WoodFloor = new LookPattern("wood_floor", new Color32(0x7F, 0x5F, 0x42, 0xFF), FloorSize);
        public static readonly LookPattern HerringboneParquet = new LookPattern("herringbone_parquet", new Color32(0x92, 0x70, 0x4D, 0xFF), FloorSize);

        /// <summary>近くで織り目が見える、寝具などの平織りの布。自作の絵。</summary>
        public static readonly LookPattern BedLinen = new LookPattern("bed_linen", new Color32(0xD8, 0xD4, 0xCE, 0xFF), LinenSize);

        /// <summary>葉脈のある葉 1 枚。自作の絵。</summary>
        public static readonly LookPattern BroadLeaf = new LookPattern("broad_leaf", new Color32(0x62, 0x87, 0x4C, 0xFF), 1f);

        /// <summary>既製のテーブルの、天板と脚の木。</summary>
        public static readonly LookPattern TablePlanks = new LookPattern("wooden_table_02", new Color32(0xB5, 0x90, 0x68, 0xFF), 1f);

        /// <summary>既製のソファの、座面とクッションの布。</summary>
        public static readonly LookPattern SofaCloth = new LookPattern("sofa_03", new Color32(0x6D, 0x58, 0x40, 0xFF), 1f);

        /// <summary>既製のソファの木と革。画像の色のまま使うので、平均を白にする。</summary>
        public static readonly LookPattern SofaFrame = new LookPattern("sofa_03", Color.white, 1f);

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
}
