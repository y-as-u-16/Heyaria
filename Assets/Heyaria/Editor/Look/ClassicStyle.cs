using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>古い洋館のようなクラシック。寄せ木の床と赤茶の木に、やわらかい午後の光。</summary>
    internal static class ClassicStyle
    {
        public static LookStyle Create()
        {
            var finish = new RoomFinish
            {
                Floor = new LookMaterial("Floor", LookPattern.HerringboneParquet, 0x8F6D4C, 0.45f),
                Wall = new LookMaterial("Wall", LookPattern.BeigeWall, 0xE4DBC8, 0.05f),
                WindowFrame = new LookMaterial("Window Frame", LookPattern.Plain, 0x5A3423, 0.4f),
                Doormat = LookMaterial.Cloth("Doormat", LookPattern.Terlenka, 0x6B2F2B),
                WallCap = new Color(0.66f, 0.56f, 0.45f),
                Baseboard = new Color(0.33f, 0.19f, 0.13f),
                Glass = new Color(1f, 0.93f, 0.78f, 0.45f),
                Background = new Color(0.89f, 0.85f, 0.78f),
            };
            var light = new RoomLight
            {
                Sky = "lebombo",
                SunRotation = Quaternion.Euler(32f, 152f, 0f),
                SunColor = new Color(1f, 0.88f, 0.7f),
                SunIntensity = 3.2f,
                SkyIntensity = 1.3f,
                FurnitureColor = new Color(1f, 0.94f, 0.86f),
                FurnitureIntensity = 0.65f,
            };
            return new LookStyle("classic", "Classic", finish, light, ClassicFurniture.All());
        }
    }
}
