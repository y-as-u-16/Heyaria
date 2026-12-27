using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>ホテル風の家具。黒いオークと真ちゅう色の金具に、角ばった形。</summary>
    internal static class HotelFurniture
    {
        private static readonly LookMaterial BedCover = LookMaterial.Cloth("Bed Cover", LookPattern.JoggingMelange, 0x5B5A5A);
        private static readonly LookMaterial Sheet = LookMaterial.Cloth("Sheet", LookPattern.JoggingMelange, 0xEDE9E3);
        private static readonly LookMaterial Headboard = LookMaterial.Cloth("Headboard", LookPattern.JoggingMelange, 0x8C857E);
        private static readonly LookMaterial SofaCloth = LookMaterial.Cloth("Sofa Cloth", LookPattern.JoggingMelange, 0x5B5A5A);
        private static readonly LookMaterial RugCloth = LookMaterial.Cloth("Rug Cloth", LookPattern.JoggingMelange, 0xD8CDBC);
        private static readonly LookMaterial RugEdge = LookMaterial.Cloth("Rug Edge", LookPattern.JoggingMelange, 0x4A4643);
        private static readonly LookMaterial LampShade = LookMaterial.Cloth("Lamp Shade", LookPattern.JoggingMelange, 0xE4E2DC);
        private static readonly LookMaterial CushionCloth = LookMaterial.Cloth("Cushion Cloth", LookPattern.JoggingMelange, 0xC9A45C);
        private static readonly LookMaterial Wood = new LookMaterial("Wood", LookPattern.BlackOak, 0x4A3A2E, 0.4f);
        private static readonly LookMaterial TableWood = new LookMaterial("Table Wood", LookPattern.BlackOak, 0x7A5638, 0.45f);
        private static readonly LookMaterial FridgePaint = new LookMaterial("Fridge Paint", LookPattern.Plain, 0x45423E, 0.65f);
        private static readonly LookMaterial Brass = new LookMaterial("Brass", LookPattern.Plain, 0xB08D57, 0.6f, 0.6f);
        private static readonly LookMaterial Soil = new LookMaterial("Soil", LookPattern.Plain, 0x3A332D, 0.1f);
        private static readonly LookMaterial PlantPot = new LookMaterial("Plant Pot", LookPattern.Plain, 0x5B5A5A, 0.5f);
        private static readonly LookMaterial Leaf = new LookMaterial("Leaf", LookPattern.Plain, 0x4F6B47, 0.4f);

        public static IReadOnlyList<FurnitureRecipe> All() => new[] { Bed(), Sofa(), Table(), Fridge(), Rug(), Plant(), Lamp(), Cushion() };

        /// <summary>縦に割った布張りの背もたれと、足元に掛けた布。色替えは、掛け布と小さい枕に効く。</summary>
        private static FurnitureRecipe Bed()
        {
            const int cover = 0, sheet = 1, wood = 2, headboard = 3;
            var recipe = new FurnitureRecipe("bed", 1f, BedCover, Sheet, Wood, Headboard);
            recipe.Box(wood, new Vector3(0.06f, 0.08f, 0f), new Vector3(4.5f, 0.16f, 2.5f), 0.02f);
            recipe.Box(wood, new Vector3(0f, 0.3f, 0f), new Vector3(4.86f, 0.28f, 2.86f), 0.03f);
            recipe.Box(wood, new Vector3(0f, 0.62f, 1.38f), new Vector3(4.86f, 0.8f, 0.1f), 0.03f);
            recipe.Box(wood, new Vector3(-2.4f, 0.74f, 0f), new Vector3(0.06f, 1.4f, 2.86f), 0.02f);
            for (var i = 0; i < 5; i++) recipe.Box(headboard, new Vector3(-2.28f, 0.94f, -1.144f + 0.572f * i), new Vector3(0.22f, 1.02f, 0.56f), 0.09f);

            recipe.Box(sheet, new Vector3(0.1f, 0.66f, -0.05f), new Vector3(4.6f, 0.5f, 2.72f), 0.13f);
            recipe.Box(sheet, new Vector3(0.62f, 0.92f, -0.05f), new Vector3(3.5f, 0.18f, 2.74f), 0.09f, 0.05f);
            foreach (var z in new[] { -0.7f, 0.6f }) recipe.Box(sheet, new Vector3(-1.72f, 1.02f, z), new Vector3(0.72f, 0.3f, 1.14f), 0.14f, 0.1f);
            foreach (var z in new[] { -0.55f, 0.45f }) recipe.Box(cover, new Vector3(-1.2f, 1.07f, z), new Vector3(0.42f, 0.26f, 0.8f), 0.12f, 0.06f);

            recipe.Box(cover, new Vector3(1.45f, 1.0f, -0.05f), new Vector3(1.3f, 0.13f, 2.8f), 0.06f);
            recipe.Box(cover, new Vector3(1.45f, 0.74f, -1.4f), new Vector3(1.3f, 0.6f, 0.07f), 0.03f);
            return recipe;
        }

        private static FurnitureRecipe Sofa()
        {
            const int cloth = 0, brass = 1;
            var recipe = new FurnitureRecipe("sofa", 1f, SofaCloth, Brass);
            recipe.Legs(brass, 5.5f, 1.5f, 0.24f, 0.08f);
            recipe.Box(cloth, new Vector3(0f, 0.4f, 0f), new Vector3(5.86f, 0.32f, 1.86f), 0.05f);
            recipe.Box(cloth, new Vector3(0f, 0.92f, 0.74f), new Vector3(5.86f, 0.9f, 0.38f), 0.07f);
            foreach (var side in new[] { -1f, 1f }) recipe.Box(cloth, new Vector3(side * 2.79f, 0.72f, 0f), new Vector3(0.28f, 0.62f, 1.86f), 0.07f);
            for (var i = -1; i <= 1; i++)
            {
                recipe.Box(cloth, new Vector3(i * 1.76f, 0.69f, -0.2f), new Vector3(1.74f, 0.3f, 1.44f), 0.09f, 0.04f);
                recipe.Box(cloth, new Vector3(i * 1.76f, 1.1f, 0.38f), new Vector3(1.7f, 0.62f, 0.34f), 0.12f, 0.03f, 8f);
            }

            return recipe;
        }

        /// <summary>板の脚と、真ちゅう色の縁。引き出しと取っ手のある側が正面。</summary>
        private static FurnitureRecipe Table()
        {
            const int wood = 0, brass = 1;
            var recipe = new FurnitureRecipe("table", 0.7f, TableWood, Brass);
            recipe.Box(wood, new Vector3(0f, 1.42f, 0f), new Vector3(3.86f, 0.16f, 3.86f), 0.03f);
            recipe.Box(brass, new Vector3(0f, 1.32f, 0f), new Vector3(3.8f, 0.05f, 3.8f), 0.01f);
            foreach (var side in new[] { -1f, 1f }) recipe.Box(wood, new Vector3(side * 1.6f, 0.65f, 0f), new Vector3(0.18f, 1.3f, 3.3f), 0.03f);
            recipe.Box(wood, new Vector3(0f, 0.75f, 0.2f), new Vector3(3.1f, 0.9f, 0.12f), 0.02f);
            recipe.Box(wood, new Vector3(0f, 1.18f, -1.62f), new Vector3(3.0f, 0.24f, 0.1f), 0.02f);
            recipe.Box(brass, new Vector3(0f, 1.18f, -1.7f), new Vector3(0.7f, 0.05f, 0.08f), 0.02f);
            return recipe;
        }

        private static FurnitureRecipe Fridge()
        {
            const int paint = 0, brass = 1;
            var recipe = new FurnitureRecipe("fridge", 1f, FridgePaint, Brass, Soil);
            recipe.Box(2, new Vector3(0f, 0.08f, 0.08f), new Vector3(1.76f, 0.16f, 1.6f), 0.03f);
            recipe.Box(2, new Vector3(0f, 1.42f, -0.68f), new Vector3(1.78f, 2.5f, 0.14f), 0.02f);
            recipe.Box(paint, new Vector3(0f, 1.45f, 0.14f), new Vector3(1.86f, 2.68f, 1.56f), 0.04f);
            recipe.Box(paint, new Vector3(0f, 0.93f, -0.8f), new Vector3(1.86f, 1.62f, 0.22f), 0.04f);
            recipe.Box(paint, new Vector3(0f, 2.28f, -0.8f), new Vector3(1.86f, 1.0f, 0.22f), 0.04f);
            recipe.Box(brass, new Vector3(-0.7f, 1.22f, -0.925f), new Vector3(0.06f, 0.86f, 0.05f), 0.02f);
            recipe.Box(brass, new Vector3(-0.7f, 2.16f, -0.925f), new Vector3(0.06f, 0.6f, 0.05f), 0.02f);
            return recipe;
        }

        private static FurnitureRecipe Rug()
        {
            const int cloth = 0, edge = 1;
            var recipe = new FurnitureRecipe("rug", 0.35f, RugCloth, RugEdge);
            recipe.Box(edge, new Vector3(0f, 0.022f, 0f), new Vector3(4.86f, 0.044f, 3.86f), 0.02f);
            recipe.Box(cloth, new Vector3(0f, 0.029f, 0f), new Vector3(4.66f, 0.058f, 3.66f), 0.02f);
            return recipe;
        }

        private static FurnitureRecipe Plant()
        {
            const int pot = 0, leaf = 1, soil = 2;
            var recipe = new FurnitureRecipe("plant", 0.8f, PlantPot, Leaf, Soil);
            recipe.Lathe(pot, (0f, 0f), (0.27f, 0f), (0.27f, 0.5f), (0.23f, 0.5f), (0.23f, 0.42f));
            recipe.Lathe(soil, (0.24f, 0.43f), (0f, 0.43f));
            for (var i = 0; i < 8; i++) recipe.Leaf(leaf, 45f * i, 0.44f, i % 2 == 0 ? 0.62f : 0.84f, 0.22f);
            for (var i = 0; i < 5; i++) recipe.Leaf(leaf, 72f * i + 20f, 0.18f, 1.04f, 0.18f);
            return recipe;
        }

        /// <summary>まっすぐな筒のかさを付けた、床に置くランプ。</summary>
        private static FurnitureRecipe Lamp()
        {
            const int shade = 0, brass = 1;
            var recipe = new FurnitureRecipe("lamp", 0.7f, LampShade, Brass);
            recipe.Lathe(brass, (0f, 0f), (0.3f, 0f), (0.3f, 0.06f), (0.03f, 0.08f), (0.03f, 2.5f));
            recipe.Lathe(shade, (0.4f, 1.95f), (0.44f, 1.95f), (0.4f, 2.7f), (0f, 2.7f));
            recipe.Lathe(shade, (0.39f, 2.68f), (0.43f, 1.95f));
            return recipe;
        }

        private static FurnitureRecipe Cushion()
        {
            const int cloth = 0;
            var recipe = new FurnitureRecipe("cushion", 0.8f, CushionCloth);
            recipe.Box(cloth, new Vector3(0f, 0.17f, 0f), new Vector3(0.88f, 0.2f, 0.88f), 0.07f, 0.07f);
            return recipe;
        }
    }
}
