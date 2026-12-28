using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>落ち着いたホテル風。濃い木と灰色の布に、低い夕方の光。</summary>
    internal static class HotelStyle
    {
        public static LookStyle Create()
        {
            var finish = new RoomFinish
            {
                Floor = new LookMaterial("Floor", LookPattern.WoodFloor, 0x6B5645, 0.45f),
                Wall = new LookMaterial("Wall", LookPattern.BeigeWall, 0xC4BBAF, 0.05f),
                WindowFrame = new LookMaterial("Window Frame", LookPattern.Plain, 0x3A332D, 0.4f),
                Doormat = LookMaterial.Cloth("Doormat", LookPattern.JoggingMelange, 0x3E3B39),
                WallCap = new Color(0.4f, 0.36f, 0.33f),
                Baseboard = new Color(0.27f, 0.22f, 0.18f),
                Glass = new Color(1f, 0.74f, 0.5f, 0.5f),
                Background = new Color(0.8f, 0.76f, 0.72f),
            };
            var light = new RoomLight
            {
                SunRotation = Quaternion.Euler(24f, 148f, 0f),
                SunColor = new Color(1f, 0.66f, 0.38f),
                SunIntensity = 6f,
                SkyTint = new Color(0.52f, 0.49f, 0.47f),
                SkyIntensity = 1.6f,
                FurnitureColor = new Color(1f, 0.84f, 0.7f),
                FurnitureIntensity = 0.7f,
            };
            var eyeLevel = new EyeLevelFinish
            {
                Ceiling = new LookMaterial("Eye Level Ceiling", LookPattern.Plain, 0xD8D0C5, 0.02f),
                Baseboard = new LookMaterial("Eye Level Baseboard", LookPattern.Plain, 0x463A31, 0.15f),
                Door = new LookMaterial("Eye Level Door", LookPattern.OakVeneer, 0x54412F, 0.4f),
                DoorHandle = new LookMaterial("Eye Level Door Handle", LookPattern.Plain, 0xB08D57, 0.6f, 0.6f),
                Curtain = new LookMaterial("Eye Level Curtain", LookPattern.JoggingMelange, 0x8C8178, 0.05f) { Glow = 0.16f },
                Rail = new LookMaterial("Eye Level Rail", LookPattern.Plain, 0x2F2B28, 0.4f),
                OutsidePicture = "outside_city",
                Outside = Color.white,
                Lamp = new Color(1f, 0.93f, 0.8f),
                LampEdge = new Color(0.76f, 0.56f, 0.36f),
                WindowLightColor = new Color(1f, 0.83f, 0.7f),
                WindowLightIntensity = 14f,
                LampLightColor = new Color(1f, 0.92f, 0.82f),
                LampLightIntensity = 9f,
                SunIntensity = 3f,
                FurnitureIntensity = 0.95f,
                FurnitureLightRotation = Quaternion.Euler(66f, 40f, 0f),
                FurnitureAmbient = 0.55f,
            };
            return new LookStyle("hotel", "Hotel", finish, light, HotelFurniture.All()) { EyeLevel = eyeLevel };
        }
    }
}
