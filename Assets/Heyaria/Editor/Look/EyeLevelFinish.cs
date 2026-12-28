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

        public LookMaterial Curtain { get; set; }

        public LookMaterial Rail { get; set; }

        /// <summary>窓の外の絵の名前。</summary>
        public string OutsidePicture { get; set; } = "outside_garden";

        /// <summary>窓の外の絵に掛ける色。</summary>
        public Color Outside { get; set; }

        /// <summary>照明の、真下から見た中心の色。</summary>
        public Color Lamp { get; set; }

        /// <summary>照明の、天井に接する縁の色。中心より暗くすると丸く見える。</summary>
        public Color LampEdge { get; set; }

        public Color WindowLightColor { get; set; }

        /// <summary>窓 1 つから入る光の量。広い窓ほど、面の明るさを下げて入れる。</summary>
        public float WindowLightIntensity { get; set; }

        public Color LampLightColor { get; set; }

        public float LampLightIntensity { get; set; }

        public float SunIntensity { get; set; }

        /// <summary>四方から家具に届く光に掛ける倍率。小さいほど影が濃い。</summary>
        public float FurnitureAmbient { get; set; }

        /// <summary>家具を照らす光の向き。壁は影をさえぎらないので、寝かせると隣の部屋の床に影が出る。</summary>
        public Quaternion FurnitureLightRotation { get; set; }

        /// <summary>動かす家具だけを照らす光の強さ。</summary>
        public float FurnitureIntensity { get; set; }

        public IEnumerable<LookMaterial> Materials => new[] { Ceiling, Baseboard, Door, DoorHandle, Curtain, Rail };
    }
}
