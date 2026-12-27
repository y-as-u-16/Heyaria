using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>模様の画像に色を掛けて、狙った色に見せる計算。</summary>
    public static class PatternTint
    {
        /// <summary>仕上がりの平均が <paramref name="wanted"/> になるように、画像に掛ける色。</summary>
        /// <param name="wanted">見せたい色。</param>
        /// <param name="average">画像の平均の色。無地なら白。</param>
        public static Color For(Color wanted, Color average)
        {
            var target = wanted.linear;
            var original = average.linear;
            return new Color(target.r / original.r, target.g / original.g, target.b / original.b).gamma;
        }

        public static Color ToUnity(this FurnitureColor color) => new Color32(color.Red, color.Green, color.Blue, 0xFF);
    }
}
