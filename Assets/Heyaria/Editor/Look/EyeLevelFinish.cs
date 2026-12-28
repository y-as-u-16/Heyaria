using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>人の目線で見るときだけの、天井や照明の仕上げと光。床・壁・窓枠は <see cref="RoomFinish"/> と同じものを使う。</summary>
    internal sealed class EyeLevelFinish
    {
        public LookMaterial Ceiling { get; set; }

        public LookMaterial Baseboard { get; set; }

        public LookMaterial Door { get; set; }

        public LookMaterial DoorHandle { get; set; }

        /// <summary>窓の外の明るさ。</summary>
        public Color Pane { get; set; }

        public Color Lamp { get; set; }

        public Color WindowLightColor { get; set; }

        public float WindowLightIntensity { get; set; }

        public Color LampLightColor { get; set; }

        public float LampLightIntensity { get; set; }

        public float SunIntensity { get; set; }

        /// <summary>動かす家具だけを照らす光の強さ。</summary>
        public float FurnitureIntensity { get; set; }

        public IEnumerable<LookMaterial> Materials => new[] { Ceiling, Baseboard, Door, DoorHandle };
    }
}
