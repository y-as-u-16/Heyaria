using Heyaria.View;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>光を受けるマテリアル 1 つの、模様と色と質感。</summary>
    internal sealed class LookMaterial
    {
        private const float ClothSmoothness = 0.05f;

        /// <param name="name">雰囲気の中で重ならない名前。アセットのファイル名になる。</param>
        /// <param name="pattern">模様。</param>
        /// <param name="rgb">仕上がりの平均の色。0xRRGGBB。</param>
        /// <param name="smoothness">つや。0 から 1。</param>
        /// <param name="metallic">金属らしさ。0 から 1。</param>
        public LookMaterial(string name, LookPattern pattern, int rgb, float smoothness, float metallic = 0f)
        {
            Name = name;
            Pattern = pattern;
            Color = LookColor.Of(rgb);
            Tint = PatternTint.For(Color, pattern.Average);
            Smoothness = smoothness;
            Metallic = metallic;
        }

        public static LookMaterial Cloth(string name, LookPattern pattern, int rgb) => new LookMaterial(name, pattern, rgb, ClothSmoothness);

        public string Name { get; }

        public LookPattern Pattern { get; }

        /// <summary>仕上がりの平均の色。</summary>
        public Color Color { get; }

        public Color Tint { get; }

        public float Smoothness { get; }

        public float Metallic { get; }

        /// <summary>自分で光って見える強さ。薄い布を通る光に使う。</summary>
        public float Glow { get; set; }
    }

    internal static class LookColor
    {
        /// <param name="rgb">0xRRGGBB。</param>
        public static Color Of(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 0xFF);
    }
}
