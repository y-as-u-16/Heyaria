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
            return new LookStyle("nordic", "Nordic", finish, light, NordicFurniture.All());
        }
    }
}
