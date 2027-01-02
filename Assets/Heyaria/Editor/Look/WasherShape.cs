using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>丸い扉が手前にある洗濯機。形はどの雰囲気でも同じで、色と角の丸みだけを変える。</summary>
    internal static class WasherShape
    {
        private const float Front = -0.8f;
        private const float DoorHeight = 0.64f;
        private const int DoorSides = 36;

        private static readonly LookMaterial Glass = new LookMaterial("Washer Glass", LookPattern.Plain, 0x36424A, 0.85f);

        /// <param name="paint">胴の色。</param>
        /// <param name="metal">扉の縁とつまみの色。</param>
        /// <param name="rounding">胴の角の丸み。</param>
        public static FurnitureRecipe Create(LookMaterial paint, LookMaterial metal, float rounding)
        {
            const int body = 0, trim = 1, glass = 2;
            var recipe = new FurnitureRecipe("washer", 1f, paint, metal, Glass);
            recipe.Box(trim, new Vector3(0f, 0.05f, 0.06f), new Vector3(1.7f, 0.1f, 1.56f), 0.02f);
            recipe.Box(body, new Vector3(0f, 0.76f, 0.06f), new Vector3(1.86f, 1.36f, 1.72f), rounding);
            recipe.Box(body, new Vector3(0f, 1.45f, 0.06f), new Vector3(1.88f, 0.08f, 1.74f), 0.03f);
            recipe.Dial(trim, new Vector3(0f, DoorHeight, Front), DoorSides, (0.52f, 0f), (0.52f, 0.05f), (0.48f, 0.09f), (0.4f, 0.09f), (0.38f, 0.04f));
            recipe.Dial(glass, new Vector3(0f, DoorHeight, Front), DoorSides, (0.39f, 0.04f), (0.3f, 0.07f), (0.16f, 0.09f), (0f, 0.1f));
            recipe.Box(trim, new Vector3(-0.45f, DoorHeight, Front - 0.1f), new Vector3(0.06f, 0.24f, 0.04f), 0.015f);
            recipe.Box(glass, new Vector3(0.34f, 1.29f, Front - 0.005f), new Vector3(0.9f, 0.14f, 0.03f), 0.01f);
            recipe.Dial(trim, new Vector3(-0.62f, 1.29f, Front), LatheShape.DefaultSides, (0.09f, 0f), (0.09f, 0.05f), (0.075f, 0.065f), (0f, 0.065f));
            return recipe;
        }
    }
}
