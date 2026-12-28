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
            var eyeLevel = new EyeLevelFinish
            {
                Ceiling = new LookMaterial("Eye Level Ceiling", LookPattern.Plain, 0xF0E9DA, 0.02f),
                Baseboard = new LookMaterial("Eye Level Baseboard", LookPattern.Plain, 0x6B4030, 0.2f),
                Door = new LookMaterial("Eye Level Door", LookPattern.OakVeneer, 0x6B3A25, 0.5f),
                DoorHandle = new LookMaterial("Eye Level Door Handle", LookPattern.Plain, 0xB8924F, 0.6f, 0.6f),
                Curtain = new LookMaterial("Eye Level Curtain", LookPattern.Terlenka, 0x8A3A33, 0.05f) { Glow = 0.2f },
                Rail = new LookMaterial("Eye Level Rail", LookPattern.Plain, 0x35312E, 0.3f),
                Outside = new Color(1f, 0.95f, 0.84f),
                Lamp = new Color(1f, 0.95f, 0.84f),
                LampEdge = new Color(0.8f, 0.64f, 0.44f),
                WindowLightColor = new Color(1f, 0.97f, 0.92f),
                WindowLightIntensity = 22f,
                LampLightColor = new Color(1f, 0.94f, 0.85f),
                LampLightIntensity = 6.5f,
                SunIntensity = 2.6f,
                FurnitureIntensity = 0.9f,
                FurnitureLightRotation = Quaternion.Euler(66f, 40f, 0f),
                FurnitureAmbient = 0.55f,
            };
            return new LookStyle("classic", "Classic", finish, light, ClassicFurniture.All()) { EyeLevel = eyeLevel };
        }
    }
}
