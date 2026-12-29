using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>クラシックの家具。赤茶の木を丸く削った脚と柱に、真ちゅう色の飾り。ソファだけは既製の形を縮めて使う。</summary>
    internal static class ClassicFurniture
    {
        private static readonly LookMaterial Bedspread = LookMaterial.Cloth("Bedspread", LookPattern.BedLinen, 0xD8CDBC);
        private static readonly LookMaterial Sheet = LookMaterial.Cloth("Sheet", LookPattern.BedLinen, 0xF0EADC);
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
        private static readonly LookMaterial Leaf = new LookMaterial("Leaf", LookPattern.BroadLeaf, 0x55703F, 0.35f);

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
                // 掛け布が柱の間で外側に垂れるように、横板は柱の内側に寄せる
                recipe.Box(wood, new Vector3(0f, 0.36f, side * 1.25f), new Vector3(4.5f, 0.3f, 0.1f), 0.03f);
                recipe.Box(wood, new Vector3(0f, 0.36f, side * 1.3f), new Vector3(4.2f, 0.16f, 0.03f), 0.012f);
            }

            recipe.Box(wood, new Vector3(-2.3f, 0.72f, 0f), new Vector3(0.1f, 1.0f, 2.5f), 0.02f);
            recipe.Box(wood, new Vector3(-2.3f, 1.2f, 0f), new Vector3(0.18f, 0.1f, 2.5f), 0.045f);
            foreach (var (middle, height, width) in new[] { (1.27f, 0.12f, 1.96f), (1.33f, 0.12f, 1.44f), (1.385f, 0.11f, 0.92f), (1.425f, 0.08f, 0.44f) })
            {
                recipe.Box(wood, new Vector3(-2.3f, middle, 0f), new Vector3(0.12f, height, width), 0.05f);
            }

            for (var i = -1; i <= 1; i++)
            {
                RaisedPanel(recipe, wood, new Vector3(-2.24f, 0.92f, i * 0.76f), 0.42f);
                RaisedPanel(recipe, wood, new Vector3(2.35f, 0.48f, i * 0.76f), 0.34f);
            }

            recipe.Box(wood, new Vector3(2.3f, 0.45f, 0f), new Vector3(0.1f, 0.6f, 2.5f), 0.02f);
            recipe.Box(wood, new Vector3(2.3f, 0.78f, 0f), new Vector3(0.18f, 0.12f, 2.5f), 0.05f);

            recipe.Box(sheet, new Vector3(0f, 0.6f, 0f), new Vector3(4.44f, 0.42f, 2.42f), 0.065f);
            recipe.Drape(cover, new DrapedCloth { Head = -1f, Foot = 2.2f, Front = -1.36f, Back = 1.36f, Top = 0.89f, FrontDrop = 0.56f, BackDrop = 0.56f, Puff = 0.06f, Wrinkle = 0.12f, Fold = 0.045f });
            recipe.Drape(sheet, new DrapedCloth { Head = -1.2f, Foot = -0.68f, Front = -1.38f, Back = 1.38f, Top = 0.915f, EndRadius = 0.06f, FrontDrop = 0.48f, BackDrop = 0.48f, Puff = 0.06f, Wrinkle = 0.12f, Fold = 0.045f });
            foreach (var z in new[] { -0.6f, 0.6f }) recipe.PipedCushion(sheet, new Vector3(-1.76f, 0.93f, z), new Vector3(0.72f, 0.26f, 1.12f), 0.12f, 0.1f, wrinkle: 0.05f, leastSteps: 1);
            recipe.PipedCushion(cover, new Vector3(-1.3f, 1.02f, 0f), new Vector3(0.4f, 0.24f, 0.94f), 0.11f, 0.06f, wrinkle: 0.03f, leastSteps: 1);
            return recipe;
        }

        /// <summary>細い縁の内側が盛り上がった、木の飾り板。</summary>
        private static void RaisedPanel(FurnitureRecipe recipe, int wood, Vector3 center, float height)
        {
            recipe.FlatBox(wood, center, new Vector3(0.06f, height, 0.66f));
            recipe.Box(wood, center, new Vector3(0.1f, height - 0.12f, 0.54f), 0.045f);
        }

        private static void Post(FurnitureRecipe recipe, int wood, int brass, Vector3 foot, float height)
        {
            const int postSides = 12;
            var top = height - 0.16f;
            var neck = (0.62f + top) / 2f;
            recipe.SmoothLathe(wood, foot, postSides, (0f, 0f), (0.06f, 0f), (0.085f, 0.05f), (0.09f, 0.1f), (0.07f, 0.17f), (0.07f, 0.2f), (0.11f, 0.22f), (0.12f, 0.25f), (0.12f, 0.55f), (0.11f, 0.58f), (0.075f, 0.6f), (0.07f, 0.63f), (0.092f, Mathf.Lerp(0.63f, neck, 0.6f)), (0.098f, neck), (0.088f, Mathf.Lerp(neck, top, 0.45f)), (0.065f, top - 0.06f), (0.075f, top - 0.04f), (0.115f, top - 0.025f), (0.12f, top - 0.01f), (0.11f, top), (0f, top));
            recipe.SmoothLathe(brass, foot, postSides, (0.05f, top), (0.035f, top + 0.015f), (0.06f, top + 0.03f), (0.077f, top + 0.055f), (0.08f, top + 0.08f), (0.072f, top + 0.108f), (0.05f, top + 0.135f), (0.02f, top + 0.15f), (0f, height));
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
                    var foot = new Vector3(x, 0f, z);
                    recipe.SmoothLathe(brass, foot, (0f, 0f), (0.05f, 0f), (0.062f, 0.02f), (0.066f, 0.09f), (0.055f, 0.1f));
                    recipe.SmoothLathe(wood, foot, (0.055f, 0.09f), (0.07f, 0.15f), (0.075f, 0.19f), (0.1f, 0.2f), (0.105f, 0.225f), (0.095f, 0.25f), (0.075f, 0.265f), (0.1f, 0.4f), (0.135f, 0.58f), (0.155f, 0.7f), (0.15f, 0.76f), (0.12f, 0.8f), (0.085f, 0.82f), (0.085f, 0.84f), (0.125f, 0.86f), (0.13f, 0.885f), (0.12f, 0.91f));
                    recipe.Box(wood, new Vector3(x, 1.12f, z), new Vector3(0.3f, 0.44f, 0.3f), 0.03f);
                }
            }

            foreach (var side in new[] { -1f, 1f })
            {
                recipe.Box(wood, new Vector3(side * 1.6f, 1.16f, 0f), new Vector3(0.12f, 0.34f, 3f), 0.02f);
                recipe.Box(wood, new Vector3(0f, 1.16f, side * 1.6f), new Vector3(3f, 0.34f, 0.12f), 0.02f);
                recipe.Box(band, new Vector3(side * 1.665f, 1.01f, 0f), new Vector3(0.03f, 0.035f, 2.88f), 0.012f);
                recipe.Box(band, new Vector3(0f, 1.01f, side * 1.665f), new Vector3(2.88f, 0.035f, 0.03f), 0.012f);
                Drawer(recipe, wood, brass, side * 0.72f);
            }

            recipe.Box(wood, new Vector3(0f, 1.355f, 0f), new Vector3(3.7f, 0.07f, 3.7f), 0.03f);
            recipe.Box(wood, new Vector3(0f, 1.43f, 0f), new Vector3(3.88f, 0.11f, 3.88f), 0.05f);
            recipe.Box(band, new Vector3(0f, 1.44f, 0f), new Vector3(3.4f, 0.1f, 3.4f), 0.01f);
            recipe.Box(wood, new Vector3(0f, 1.445f, 0f), new Vector3(3.16f, 0.1f, 3.16f), 0.01f);
            return recipe;
        }

        /// <summary>盛り上がった前板と、丸い取っ手の付いた引き出し。</summary>
        private static void Drawer(FurnitureRecipe recipe, int wood, int brass, float x)
        {
            recipe.Box(wood, new Vector3(x, 1.17f, -1.67f), new Vector3(1.34f, 0.25f, 0.06f), 0.02f);
            recipe.Box(wood, new Vector3(x, 1.17f, -1.69f), new Vector3(1.2f, 0.15f, 0.06f), 0.02f);
            recipe.Box(brass, new Vector3(x, 1.17f, -1.722f), new Vector3(0.13f, 0.13f, 0.02f), 0.01f);
            recipe.Box(brass, new Vector3(x, 1.17f, -1.765f), new Vector3(0.085f, 0.085f, 0.085f), 0.042f);
        }

        /// <summary>角の丸い、昔の形の冷蔵庫。</summary>
        private static FurnitureRecipe Fridge()
        {
            const int paint = 0, brass = 1, dark = 2;
            var recipe = new FurnitureRecipe("fridge", 1f, FridgePaint, Brass, Dark);
            foreach (var x in new[] { -0.72f, 0.72f })
            {
                foreach (var z in new[] { -0.6f, 0.7f }) recipe.Lathe(brass, new Vector3(x, 0f, z), (0f, 0f), (0.05f, 0f), (0.06f, 0.015f), (0.06f, 0.05f), (0.045f, 0.07f), (0.075f, 0.22f), (0.09f, 0.34f));
            }

            recipe.Box(paint, new Vector3(0f, 1.48f, 0.16f), new Vector3(1.88f, 2.6f, 1.54f), 0.3f);
            recipe.Box(dark, new Vector3(0f, 1.44f, -0.6f), new Vector3(1.6f, 2.3f, 0.14f), 0.06f);
            recipe.Box(paint, new Vector3(0f, 1.0f, -0.74f), new Vector3(1.84f, 1.58f, 0.3f), 0.14f);
            recipe.Box(paint, new Vector3(0f, 2.26f, -0.74f), new Vector3(1.84f, 0.88f, 0.3f), 0.14f);
            foreach (var (middle, length) in new[] { (1.2f, 0.6f), (2.16f, 0.4f) })
            {
                recipe.Box(brass, new Vector3(-0.66f, middle, -0.895f), new Vector3(0.13f, length + 0.08f, 0.02f), 0.01f);
                recipe.Box(brass, new Vector3(-0.66f, middle, -0.955f), new Vector3(0.06f, length, 0.05f), 0.024f);
                foreach (var end in new[] { -1f, 1f }) recipe.Box(brass, new Vector3(-0.66f, middle + end * (length / 2f - 0.05f), -0.925f), new Vector3(0.05f, 0.07f, 0.07f), 0.02f);
            }

            // 右側のちょうつがいと、下の扉を横切る 3 本の飾り
            foreach (var height in new[] { 0.42f, 1.58f, 2.02f, 2.52f }) recipe.Box(brass, new Vector3(0.86f, height, -0.74f), new Vector3(0.14f, 0.1f, 0.2f), 0.03f);
            recipe.Box(brass, new Vector3(0.3f, 2.4f, -0.9f), new Vector3(0.6f, 0.08f, 0.04f), 0.02f);
            for (var i = -1; i <= 1; i++) recipe.Box(brass, new Vector3(0.1f, 0.5f + 0.07f * i, -0.892f), new Vector3(1.2f, 0.022f, 0.02f), 0.01f);
            return recipe;
        }

        /// <summary>縁取りを重ね、左右に房の付いた、じゅうたん風のラグ。</summary>
        private static FurnitureRecipe Rug()
        {
            const int cloth = 0, border = 1, line = 2, tassels = 44;
            var recipe = new FurnitureRecipe("rug", 0.35f, RugCloth, RugBorder, RugLine);
            recipe.Tier(border, 4.66f, 3.88f, 0.034f);
            recipe.Tier(line, 4.46f, 3.68f, 0.039f);
            recipe.Tier(border, 4.38f, 3.6f, 0.044f);
            recipe.Tier(line, 3.8f, 3.02f, 0.049f);
            recipe.Tier(border, 3.74f, 2.96f, 0.0525f);
            recipe.Tier(line, 3.62f, 2.84f, 0.0555f);
            recipe.Tier(cloth, 3.56f, 2.78f, 0.0585f);
            for (var i = 0; i < tassels; i++)
            {
                var z = Mathf.Lerp(-1.89f, 1.89f, i / (tassels - 1f));
                foreach (var side in new[] { -1f, 1f }) recipe.FlatBox(line, new Vector3(side * 2.38f, 0.012f, z), new Vector3(0.12f, 0.016f, 0.036f));
            }

            return recipe;
        }

        /// <summary>足の付いた白い鉢に、細い葉が弓なりに広がるシダ。</summary>
        private static FurnitureRecipe Plant()
        {
            const int pot = 0, leaf = 1, soil = 2;
            var recipe = new FurnitureRecipe("plant", 0.8f, PlantPot, Leaf, Dark);
            recipe.SmoothLathe(pot, Vector3.zero, (0f, 0f), (0.19f, 0f), (0.2f, 0.015f), (0.2f, 0.045f), (0.17f, 0.06f), (0.1f, 0.085f), (0.085f, 0.12f), (0.1f, 0.15f), (0.17f, 0.18f), (0.225f, 0.24f), (0.25f, 0.32f), (0.255f, 0.42f), (0.265f, 0.46f), (0.3f, 0.49f), (0.31f, 0.505f), (0.31f, 0.53f), (0.295f, 0.54f), (0.26f, 0.53f), (0.24f, 0.44f));
            recipe.Lathe(soil, (0.25f, 0.47f), (0f, 0.48f));
            foreach (var (count, reach, rise, width, turn) in new[] { (13, 0.485f, 0.34f, 0.1f, 0f), (12, 0.45f, 0.56f, 0.095f, 14f), (10, 0.36f, 0.76f, 0.085f, 5f), (7, 0.24f, 0.92f, 0.07f, 31f) })
            {
                for (var i = 0; i < count; i++) recipe.BroadLeaf(leaf, 0.46f, turn + 360f * i / count, reach, rise * (i % 2 == 0 ? 1f : 0.9f), width);
            }

            return recipe;
        }

        /// <summary>真ちゅう色の削り出しの柱に、すその広いかさ。すそに玉の飾りを下げる。</summary>
        private static FurnitureRecipe Lamp()
        {
            const int shade = 0, brass = 1, beads = 28;
            var recipe = new FurnitureRecipe("lamp", 0.7f, LampShade, Brass);
            recipe.SmoothLathe(brass, Vector3.zero, (0f, 0f), (0.31f, 0f), (0.32f, 0.015f), (0.32f, 0.04f), (0.29f, 0.06f), (0.2f, 0.08f), (0.12f, 0.11f), (0.07f, 0.17f), (0.05f, 0.28f), (0.055f, 0.31f), (0.085f, 0.35f), (0.095f, 0.4f), (0.085f, 0.45f), (0.05f, 0.5f), (0.038f, 0.55f), (0.034f, 1.24f), (0.05f, 1.27f), (0.075f, 1.31f), (0.08f, 1.36f), (0.06f, 1.41f), (0.034f, 1.46f), (0.028f, 1.55f), (0.024f, 2.71f), (0.045f, 2.73f), (0.045f, 2.755f), (0.02f, 2.78f), (0f, 2.8f));
            // すそへ向かって、弓なりに広がる
            recipe.Lathe(shade, (0.44f, 1.94f), (0.462f, 1.94f), (0.458f, 1.985f), (0.445f, 1.985f));
            recipe.SmoothLathe(shade, Vector3.zero, (0.445f, 1.985f), (0.395f, 2.06f), (0.345f, 2.17f), (0.3f, 2.32f), (0.265f, 2.5f), (0.245f, 2.66f));
            recipe.Lathe(shade, (0.245f, 2.66f), (0.253f, 2.66f), (0.253f, 2.7f), (0f, 2.7f));
            recipe.Lathe(shade, (0.235f, 2.68f), (0.255f, 2.5f), (0.29f, 2.32f), (0.335f, 2.17f), (0.385f, 2.06f), (0.445f, 1.94f));
            for (var i = 0; i < beads; i++)
            {
                var angle = 2f * Mathf.PI * i / beads;
                recipe.FlatBox(brass, new Vector3(Mathf.Cos(angle) * 0.45f, 1.915f, Mathf.Sin(angle) * 0.45f), new Vector3(0.016f, 0.055f, 0.016f));
            }

            return recipe;
        }

        private static FurnitureRecipe Cushion()
        {
            const int cloth = 0, piping = 1;
            var recipe = new FurnitureRecipe("cushion", 0.8f, CushionCloth, RugBorder);
            recipe.PipedCushion(cloth, new Vector3(0f, 0.17f, 0f), new Vector3(0.86f, 0.2f, 0.86f), 0.09f, 0.07f, wrinkle: 0.03f, pipingSlot: piping);
            return recipe;
        }
    }
}
