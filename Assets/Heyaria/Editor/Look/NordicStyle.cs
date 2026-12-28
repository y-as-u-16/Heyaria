using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>明るい北欧・ジャパンディ。白い壁に、昼の光。</summary>
    internal static class NordicStyle
    {
        public static LookStyle Create()
        {
            var finish = new RoomFinish
            {
                Floor = new LookMaterial("Floor", LookPattern.LaminateFloor, 0xC2A482, 0.35f),
                Wall = new LookMaterial("Wall", LookPattern.BeigeWall, 0xE9E6E0, 0.05f),
                WindowFrame = new LookMaterial("Window Frame", LookPattern.Plain, 0xECEAE6, 0.3f),
                Doormat = LookMaterial.Cloth("Doormat", LookPattern.Terlenka, 0x7C7872),
                WallCap = new Color(0.92f, 0.905f, 0.88f),
                Baseboard = new Color(0.82f, 0.79f, 0.75f),
                Glass = new Color(0.78f, 0.9f, 0.98f, 0.45f),
                Background = new Color(0.86f, 0.88f, 0.9f),
            };
            var light = new RoomLight
            {
                SunRotation = Quaternion.Euler(38f, 155f, 0f),
                SunColor = new Color(1f, 0.95f, 0.88f),
                SunIntensity = 2.1f,
                SkyIntensity = 1.35f,
                FurnitureColor = new Color(1f, 0.95f, 0.88f),
                FurnitureIntensity = 0.55f,
            };
            var eyeLevel = new EyeLevelFinish
            {
                Ceiling = new LookMaterial("Eye Level Ceiling", LookPattern.Plain, 0xEDECE8, 0.02f),
                Baseboard = new LookMaterial("Eye Level Baseboard", LookPattern.Plain, 0xE6E0D9, 0.25f),
                Door = new LookMaterial("Eye Level Door", LookPattern.OakVeneer, 0xC4A078, 0.35f),
                DoorHandle = new LookMaterial("Eye Level Door Handle", LookPattern.Plain, 0x45423E, 0.5f),
                Curtain = new LookMaterial("Eye Level Curtain", LookPattern.Terlenka, 0xE9E3D8, 0.05f) { Glow = 0.36f },
                Rail = new LookMaterial("Eye Level Rail", LookPattern.Plain, 0x6B6A68, 0.3f),
                Outside = Color.white,
                Lamp = new Color(1f, 0.975f, 0.92f),
                LampEdge = new Color(0.8f, 0.72f, 0.62f),
                WindowLightColor = new Color(0.95f, 0.98f, 1f),
                WindowLightIntensity = 25f,
                LampLightColor = new Color(1f, 0.95f, 0.88f),
                LampLightIntensity = 4.5f,
                SunIntensity = 2.2f,
                FurnitureIntensity = 0.9f,
                FurnitureLightRotation = Quaternion.Euler(66f, 40f, 0f),
                FurnitureAmbient = 0.55f,
            };
            return new LookStyle("nordic", "Nordic", finish, light, NordicFurniture.All()) { EyeLevel = eyeLevel };
        }
    }
}
