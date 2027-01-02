using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.View
{
    internal enum HairStyle
    {
        Short,
        Bob,
        Long,
        Bun,
    }

    /// <summary>住む人の見た目。だれか分かるように、髪型と服の色を変える。</summary>
    internal sealed class ResidentLook
    {
        private const float AdultHeight = 3.04f;
        private static readonly ResidentLook Somebody = new ResidentLook(0xE0B899, 0x4A382E, HairStyle.Short, 0x8D9A8B, 0xD9CFBF);

        // キーは、依頼の名前から「さん」を除いたもの
        private static readonly IReadOnlyDictionary<string, ResidentLook> Looks = new Dictionary<string, ResidentLook>
        {
            ["ハル"] = new ResidentLook(0xE8C4A6, 0x6B4A36, HairStyle.Bob, 0x7E98AA, 0xE2D8C6),
            ["ソウタ"] = new ResidentLook(0xD9AE8A, 0x33291F, HairStyle.Short, 0xE9E4DA, 0x59616B),
            ["ミオ"] = new ResidentLook(0xE0B592, 0x3A2A24, HairStyle.Bun, 0xC9785C, 0x4E5A55),
            ["アオイ"] = new ResidentLook(0xE8C7AC, 0x2C2726, HairStyle.Long, 0x7F8A6E, 0x4B4744),
            ["ゲン"] = new ResidentLook(0xD3A580, 0xA9A49C, HairStyle.Short, 0x8A5A3C, 0x6D6558),
            ["カホ"] = new ResidentLook(0xE9C6A8, 0x7A523A, HairStyle.Long, 0xD9A94E, 0xE6DED0),
            ["リク"] = new ResidentLook(0xDDB390, 0x2F2A29, HairStyle.Short, 0x44566B, 0x8B8172),
            ["トメ"] = new ResidentLook(0xE0B698, 0xCFCAC2, HairStyle.Bun, 0x8F7A93, 0x5E5A58, 0.93f),
            ["マオ"] = new ResidentLook(0xE6BE9C, 0x40302A, HairStyle.Bun, 0xD86F5B, 0x47536A, 0.86f),
        };

        private ResidentLook(int skin, int hair, HairStyle style, int top, int bottom, float size = 1f)
        {
            Skin = ColorOf(skin);
            Hair = ColorOf(hair);
            Style = style;
            Top = ColorOf(top);
            Bottom = ColorOf(bottom);
            Height = AdultHeight * size;
        }

        public Color Skin { get; }

        public Color Hair { get; }

        public HairStyle Style { get; }

        public Color Top { get; }

        public Color Bottom { get; }

        /// <summary>身長。単位はマス。</summary>
        public float Height { get; }

        /// <param name="name">住む人の名前。「さん」は付いていてもよい。</param>
        public static ResidentLook Of(string name) => Looks.TryGetValue(name.Replace("さん", ""), out var look) ? look : Somebody;

        private static Color ColorOf(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
