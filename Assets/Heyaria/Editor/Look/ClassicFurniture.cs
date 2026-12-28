using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>クラシックの家具。赤茶の木を丸く削った脚と柱に、真ちゅう色の飾り。ソファだけは既製の形を縮めて使う。</summary>
    internal static class ClassicFurniture
    {
        private static readonly LookMaterial Bedspread = LookMaterial.Cloth("Bedspread", LookPattern.Terlenka, 0xD8CDBC);
        private static readonly LookMaterial Sheet = LookMaterial.Cloth("Sheet", LookPattern.Terlenka, 0xF0EADC);
        private static readonly LookMaterial SofaCloth = LookMaterial.Cloth("Sofa Cloth", LookPattern.SofaCloth, 0xC9A45C);
        private static readonly LookMaterial SofaFrame = new LookMaterial("Sofa Frame", LookPattern.SofaFrame, 0xFFFFFF, 0.35f);
        private static readonly LookMaterial RugCloth = LookMaterial.Cloth("Rug Cloth", LookPattern.Terlenka, 0xD8CDBC);
        private static readonly LookMaterial RugBorder = LookMaterial.Cloth("Rug Border", LookPattern.Terlenka, 0x7A322D);
        private static readonly LookMaterial RugLine = LookMaterial.Cloth("Rug Line", LookPattern.Terlenka, 0xC9A45C);
        private static readonly LookMaterial LampShade = LookMaterial.Cloth("Lamp Shade", LookPattern.Terlenka, 0xE4E2DC);
        private static readonly LookMaterial CushionCloth = LookMaterial.Cloth("Cushion Cloth", LookPattern.Terlenka, 0xC9A45C);
        private static readonly LookMaterial Wood = new LookMaterial("Wood", LookPattern.OakVeneer, 0x6B3A25, 0.5f);
        private static readonly LookMaterial TableWood = new LookMaterial("Table Wood", LookPattern.OakVeneer, 0x7A5638, 0.5f);
        private static readonly LookMaterial FridgePaint = new LookMaterial("Fridge Paint", LookPattern.Plain, 0xD8CDBC, 0.7f);
        private static readonly LookMaterial Brass = new LookMaterial("Brass", LookPattern.Plain, 0xB8924F, 0.6f, 0.6f);
        private static readonly LookMaterial Dark = new LookMaterial("Dark", LookPattern.Plain, 0x3A2A20, 0.1f);
        private static readonly LookMaterial PlantPot = new LookMaterial("Plant Pot", LookPattern.Plain, 0xE4E2DC, 0.5f);
        private static readonly LookMaterial Leaf = new LookMaterial("Leaf", LookPattern.Plain, 0x55703F, 0.4f);

        public static IReadOnlyList<FurnitureRecipe> All() => new[] { Bed(), Sofa(), Table(), Fridge(), Rug(), Plant(), Lamp(), Cushion() };

        /// <summary>四隅に削り出しの柱を立て、頭側の板は中央を高くする。</summary>
        private static FurnitureRecipe Bed()
        {
            const int cover = 0, sheet = 1, wood = 2, brass = 3;
            var recipe = new FurnitureRecipe("bed", 1f, Bedspread, Sheet, Wood, Brass);
            foreach (var side in new[] { -1f, 1f })
            {
                Post(recipe, wood, brass, new Vector3(-2.29f, 0f, side * 1.29f), 1.5f);
                Post(recipe, wood, brass, new Vector3(2.29f, 0f, side * 1.29f), 1.08f);
                recipe.Box(wood, new Vector3(0f, 0.36f, side * 1.34f), new Vector3(4.5f, 0.3f, 0.1f), 0.03f);
            }

            recipe.Box(wood, new Vector3(-2.3f, 0.72f, 0f), new Vector3(0.1f, 1.0f, 2.5f), 0.02f);
            recipe.Box(wood, new Vector3(-2.3f, 1.2f, 0f), new Vector3(0.18f, 0.12f, 2.5f), 0.05f);
            recipe.Box(wood, new Vector3(-2.3f, 1.3f, 0f), new Vector3(0.14f, 0.14f, 1.7f), 0.06f);
            recipe.Box(wood, new Vector3(-2.3f, 1.39f, 0f), new Vector3(0.12f, 0.12f, 0.9f), 0.05f);
            for (var i = -1; i <= 1; i++) recipe.Box(wood, new Vector3(-2.24f, 0.92f, i * 0.76f), new Vector3(0.08f, 0.4f, 0.62f), 0.03f);

            recipe.Box(wood, new Vector3(2.3f, 0.45f, 0f), new Vector3(0.1f, 0.6f, 2.5f), 0.02f);
            recipe.Box(wood, new Vector3(2.3f, 0.78f, 0f), new Vector3(0.18f, 0.12f, 2.5f), 0.05f);
            for (var i = -1; i <= 1; i++) recipe.Box(wood, new Vector3(2.35f, 0.48f, i * 0.76f), new Vector3(0.08f, 0.3f, 0.62f), 0.03f);

            recipe.Box(sheet, new Vector3(0f, 0.6f, 0f), new Vector3(4.44f, 0.42f, 2.5f), 0.12f);
            recipe.Box(cover, new Vector3(0.55f, 0.72f, 0f), new Vector3(3.3f, 0.34f, 2.62f), 0.12f, 0.08f);
            recipe.Box(sheet, new Vector3(-0.98f, 0.86f, 0f), new Vector3(0.42f, 0.12f, 2.6f), 0.06f);
            foreach (var z in new[] { -0.6f, 0.6f }) recipe.Box(sheet, new Vector3(-1.74f, 0.95f, z), new Vector3(0.68f, 0.26f, 1.08f), 0.12f, 0.08f);
            recipe.Box(cover, new Vector3(-1.32f, 0.99f, 0f), new Vector3(0.36f, 0.24f, 0.9f), 0.11f, 0.05f);
            return recipe;
        }

        private static void Post(FurnitureRecipe recipe, int wood, int brass, Vector3 foot, float height)
        {
            var top = height - 0.16f;
            recipe.Lathe(wood, foot, (0f, 0f), (0.07f, 0f), (0.1f, 0.12f), (0.07f, 0.2f), (0.12f, 0.24f), (0.12f, 0.56f), (0.07f, 0.62f), (0.1f, (0.62f + top) / 2f), (0.07f, top - 0.06f), (0.12f, top), (0f, top));
            recipe.Lathe(brass, foot, (0.04f, top), (0.08f, top + 0.06f), (0.06f, top + 0.12f), (0f, height));
        }

        private static FurnitureRecipe Sofa()
        {
            var recipe = new FurnitureRecipe("sofa", 1f, SofaCloth, SofaFrame);
            recipe.Model("sofa_03", new Vector3(5.86f, 1.5f, 1.88f), "cloth", "frame");
            return recipe;
        }

        /// <summary>縁に帯を回した天板と、削り出しの脚。引き出しのある側が正面。</summary>
        private static FurnitureRecipe Table()
        {
            const int wood = 0, brass = 1, band = 2;
            var recipe = new FurnitureRecipe("table", 0.7f, TableWood, Brass, Wood);
            foreach (var x in new[] { -1.58f, 1.58f })
            {
                foreach (var z in new[] { -1.58f, 1.58f })
                {
                    recipe.Lathe(wood, new Vector3(x, 0f, z), (0f, 0f), (0.07f, 0f), (0.11f, 0.1f), (0.07f, 0.18f), (0.09f, 0.26f), (0.16f, 0.72f), (0.08f, 0.84f), (0.13f, 0.9f));
                    recipe.Box(wood, new Vector3(x, 1.12f, z), new Vector3(0.3f, 0.44f, 0.3f), 0.02f);
                }
            }

            foreach (var side in new[] { -1f, 1f })
            {
                recipe.Box(wood, new Vector3(side * 1.6f, 1.16f, 0f), new Vector3(0.12f, 0.34f, 3f), 0.02f);
                recipe.Box(wood, new Vector3(0f, 1.16f, side * 1.6f), new Vector3(3f, 0.34f, 0.12f), 0.02f);
            }

            recipe.Box(wood, new Vector3(0f, 1.16f, -1.67f), new Vector3(1.5f, 0.24f, 0.06f), 0.02f);
            recipe.Box(brass, new Vector3(0f, 1.16f, -1.73f), new Vector3(0.12f, 0.12f, 0.12f), 0.05f);
            recipe.Box(wood, new Vector3(0f, 1.355f, 0f), new Vector3(3.7f, 0.07f, 3.7f), 0.03f);
            recipe.Box(wood, new Vector3(0f, 1.43f, 0f), new Vector3(3.88f, 0.11f, 3.88f), 0.05f);
            recipe.Box(band, new Vector3(0f, 1.44f, 0f), new Vector3(3.4f, 0.1f, 3.4f), 0.01f);
            recipe.Box(wood, new Vector3(0f, 1.445f, 0f), new Vector3(3.16f, 0.1f, 3.16f), 0.01f);
            return recipe;
        }

        /// <summary>角の丸い、昔の形の冷蔵庫。</summary>
        private static FurnitureRecipe Fridge()
        {
            const int paint = 0, brass = 1, dark = 2;
            var recipe = new FurnitureRecipe("fridge", 1f, FridgePaint, Brass, Dark);
            foreach (var x in new[] { -0.72f, 0.72f })
            {
                foreach (var z in new[] { -0.6f, 0.7f }) recipe.Lathe(brass, new Vector3(x, 0f, z), (0f, 0f), (0.06f, 0f), (0.09f, 0.34f));
            }

            recipe.Box(paint, new Vector3(0f, 1.48f, 0.16f), new Vector3(1.88f, 2.6f, 1.54f), 0.3f);
            recipe.Box(dark, new Vector3(0f, 1.44f, -0.6f), new Vector3(1.6f, 2.3f, 0.14f), 0.06f);
            recipe.Box(paint, new Vector3(0f, 1.0f, -0.74f), new Vector3(1.84f, 1.58f, 0.3f), 0.14f);
            recipe.Box(paint, new Vector3(0f, 2.26f, -0.74f), new Vector3(1.84f, 0.88f, 0.3f), 0.14f);
            recipe.Box(brass, new Vector3(-0.66f, 1.2f, -0.91f), new Vector3(0.1f, 0.6f, 0.07f), 0.03f);
            recipe.Box(brass, new Vector3(-0.66f, 2.16f, -0.91f), new Vector3(0.1f, 0.4f, 0.07f), 0.03f);
            recipe.Box(brass, new Vector3(0.3f, 2.4f, -0.9f), new Vector3(0.6f, 0.08f, 0.04f), 0.02f);
            return recipe;
        }

        /// <summary>縁取りを重ねた、じゅうたん風のラグ。</summary>
        private static FurnitureRecipe Rug()
        {
            const int cloth = 0, border = 1, line = 2;
            var recipe = new FurnitureRecipe("rug", 0.35f, RugCloth, RugBorder, RugLine);
            recipe.Tier(border, 4.88f, 3.88f, 0.036f);
            recipe.Tier(line, 4.56f, 3.56f, 0.042f);
            recipe.Tier(border, 4.46f, 3.46f, 0.047f);
            recipe.Tier(line, 3.86f, 2.86f, 0.052f);
            recipe.Tier(cloth, 3.76f, 2.76f, 0.058f);
            return recipe;
        }

        /// <summary>足の付いた白い鉢。</summary>
        private static FurnitureRecipe Plant()
        {
            const int pot = 0, leaf = 1, soil = 2;
            var recipe = new FurnitureRecipe("plant", 0.8f, PlantPot, Leaf, Dark);
            recipe.Lathe(pot, (0f, 0f), (0.2f, 0f), (0.2f, 0.05f), (0.09f, 0.12f), (0.24f, 0.26f), (0.26f, 0.46f), (0.31f, 0.5f), (0.31f, 0.54f), (0.24f, 0.54f), (0.24f, 0.44f));
            recipe.Lathe(soil, (0.25f, 0.45f), (0f, 0.45f));
            for (var i = 0; i < 9; i++) recipe.Leaf(leaf, 40f * i, 0.45f, i % 2 == 0 ? 0.55f : 0.8f, 0.2f);
            for (var i = 0; i < 5; i++) recipe.Leaf(leaf, 72f * i + 20f, 0.2f, 1.04f, 0.18f);
            return recipe;
        }

        /// <summary>真ちゅう色の削り出しの柱に、すその広いかさ。</summary>
        private static FurnitureRecipe Lamp()
        {
            const int shade = 0, brass = 1;
            var recipe = new FurnitureRecipe("lamp", 0.7f, LampShade, Brass);
            recipe.Lathe(brass, (0f, 0f), (0.32f, 0f), (0.32f, 0.05f), (0.12f, 0.12f), (0.05f, 0.3f), (0.09f, 0.42f), (0.04f, 0.54f), (0.04f, 1.3f), (0.08f, 1.38f), (0.03f, 1.48f), (0.03f, 2.72f), (0.05f, 2.76f), (0f, 2.8f));
            recipe.Lathe(shade, (0.42f, 1.9f), (0.46f, 1.9f), (0.32f, 2.2f), (0.24f, 2.7f), (0f, 2.7f));
            recipe.Lathe(shade, (0.23f, 2.68f), (0.31f, 2.19f), (0.45f, 1.9f));
            return recipe;
        }

        private static FurnitureRecipe Cushion()
        {
            const int cloth = 0, piping = 1;
            var recipe = new FurnitureRecipe("cushion", 0.8f, CushionCloth, RugBorder);
            recipe.Box(cloth, new Vector3(0f, 0.17f, 0f), new Vector3(0.86f, 0.2f, 0.86f), 0.09f, 0.07f);
            recipe.Box(piping, new Vector3(0f, 0.17f, 0f), new Vector3(0.9f, 0.04f, 0.9f), 0.02f);
            return recipe;
        }
    }
}
