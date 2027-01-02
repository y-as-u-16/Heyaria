using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>北欧風の家具。明るい木と、丸みのある形。</summary>
    internal static class NordicFurniture
    {
        private static readonly LookMaterial BedCover = LookMaterial.Cloth("Bed Cover", LookPattern.BedLinen, 0x9FA892);
        private static readonly LookMaterial Sheet = LookMaterial.Cloth("Sheet", LookPattern.BedLinen, 0xECE8E1);
        private static readonly LookMaterial SofaCloth = LookMaterial.Cloth("Sofa Cloth", LookPattern.JoggingMelange, 0xD8CDBC);
        private static readonly LookMaterial RugCloth = LookMaterial.Cloth("Rug Cloth", LookPattern.JoggingMelange, 0xD8CDBC);
        private static readonly LookMaterial LampShade = LookMaterial.Cloth("Lamp Shade", LookPattern.Terlenka, 0xE4E2DC);
        private static readonly LookMaterial CushionCloth = LookMaterial.Cloth("Cushion Cloth", LookPattern.Terlenka, 0xC9A45C);
        private static readonly LookMaterial Wood = new LookMaterial("Wood", LookPattern.OakVeneer, 0xB99268, 0.3f);
        private static readonly LookMaterial TableWood = new LookMaterial("Table Wood", LookPattern.TablePlanks, 0xBE9A70, 0.35f);
        private static readonly LookMaterial FridgePaint = new LookMaterial("Fridge Paint", LookPattern.Plain, 0xE4E2DC, 0.6f);
        private static readonly LookMaterial Metal = new LookMaterial("Metal", LookPattern.Plain, 0x45423E, 0.5f);
        private static readonly LookMaterial PlantPot = new LookMaterial("Plant Pot", LookPattern.Plain, 0xE4E2DC, 0.4f);
        private static readonly LookMaterial Leaf = new LookMaterial("Leaf", LookPattern.BroadLeaf, 0x55744A, 0.35f);
        private static readonly LookMaterial Soil = new LookMaterial("Soil", LookPattern.Plain, 0x3B2E25, 0.02f);
        private static readonly LookMaterial DeskWood = new LookMaterial("Desk Wood", LookPattern.OakVeneer, 0xC4A078, 0.3f);
        private static readonly LookMaterial ShelfWood = new LookMaterial("Shelf Wood", LookPattern.OakVeneer, 0xC4A078, 0.3f);
        private static readonly LookMaterial ChairCloth = LookMaterial.Cloth("Chair Cloth", LookPattern.JoggingMelange, 0x9FA892);
        private static readonly LookMaterial Paper = new LookMaterial("Paper", LookPattern.Plain, 0xEDE8DC, 0.1f);
        private static readonly LookMaterial BookRed = new LookMaterial("Book Red", LookPattern.Plain, 0xB5654A, 0.2f);
        private static readonly LookMaterial BookBlue = new LookMaterial("Book Blue", LookPattern.Plain, 0x6C8496, 0.2f);
        private static readonly LookMaterial BookGreen = new LookMaterial("Book Green", LookPattern.Plain, 0x8A9A7B, 0.2f);
        private static readonly LookMaterial BookYellow = new LookMaterial("Book Yellow", LookPattern.Plain, 0xD0A85C, 0.2f);

        public static IReadOnlyList<FurnitureRecipe> All() => new[] { Bed(), Sofa(), Table(), Fridge(), Desk(), Chair(), Shelf(), Rug(), Plant(), Lamp(), Cushion(), WasherShape.Create(FridgePaint, Metal, 0.08f) };

        /// <summary>頭は左、奥に低い背板。手前の長い辺から寝起きする。</summary>
        private static FurnitureRecipe Bed()
        {
            const int cover = 0, sheet = 1, wood = 2;
            var recipe = new FurnitureRecipe("bed", 1f, BedCover, Sheet, Wood);
            recipe.Legs(wood, 4.5f, 2.5f, 0.2f, 0.16f);
            // 手前と足元は、掛け布団が外側に垂れる分だけ台を引っ込める
            recipe.Box(wood, new Vector3(-0.065f, 0.32f, 0.065f), new Vector3(4.73f, 0.28f, 2.73f), 0.05f);
            recipe.Box(wood, new Vector3(-2.36f, 0.82f, 0f), new Vector3(0.14f, 1.3f, 2.86f), 0.05f);
            recipe.Box(wood, new Vector3(0f, 0.6f, 1.37f), new Vector3(4.86f, 0.74f, 0.12f), 0.05f);
            recipe.Box(sheet, new Vector3(0.01f, 0.66f, 0.01f), new Vector3(4.54f, 0.44f, 2.58f), 0.13f);
            foreach (var z in new[] { 0.6f, -0.7f }) recipe.Box(sheet, new Vector3(-1.75f, 1.0f, z), new Vector3(0.82f, 0.3f, 1.12f), 0.14f, 0.1f, wrinkle: 0.06f);
            recipe.Drape(cover, new DrapedCloth { Head = -0.95f, Foot = 2.36f, Front = -1.36f, Back = 1.3f, Top = 0.96f, FrontDrop = 0.6f, FootDrop = 0.6f, Puff = 0.05f, Wrinkle = 0.12f, Fold = 0.055f });
            recipe.Drape(sheet, new DrapedCloth { Head = -1.16f, Foot = -0.62f, Front = -1.38f, Back = 1.31f, Top = 0.985f, EndRadius = 0.06f, FrontDrop = 0.52f, Puff = 0.05f, Wrinkle = 0.12f, Fold = 0.055f });
            return recipe;
        }

        /// <summary>細い木の脚と台に、箱形のクッションを載せた低いソファ。</summary>
        private static FurnitureRecipe Sofa()
        {
            const int cloth = 0, wood = 1;
            var recipe = new FurnitureRecipe("sofa", 1f, SofaCloth, Wood);
            foreach (var x in new[] { -2.6f, 0f, 2.6f })
            {
                foreach (var z in new[] { -0.7f, 0.7f }) recipe.Lathe(wood, new Vector3(x, 0f, z), (0f, 0f), (0.035f, 0f), (0.06f, 0.38f));
            }

            recipe.Box(wood, new Vector3(0f, 0.4f, 0f), new Vector3(5.7f, 0.1f, 1.74f), 0.03f);
            recipe.Box(cloth, new Vector3(0f, 0.54f, 0f), new Vector3(5.5f, 0.2f, 1.76f), 0.06f);
            recipe.Box(cloth, new Vector3(0f, 0.86f, 0.82f), new Vector3(5.5f, 0.84f, 0.24f), 0.08f);
            foreach (var side in new[] { -1f, 1f })
            {
                recipe.Box(cloth, new Vector3(side * 2.79f, 0.8f, 0f), new Vector3(0.28f, 0.72f, 1.88f), 0.09f);
                recipe.PipedCushion(cloth, new Vector3(side * 1.32f, 0.78f, -0.13f), new Vector3(2.62f, 0.3f, 1.62f), 0.09f, 0.05f, wrinkle: 0.025f);
                recipe.PipedCushion(cloth, new Vector3(side * 1.32f, 1.17f, 0.52f), new Vector3(2.58f, 0.3f, 0.62f), 0.11f, 0.07f, tilt: -78f, wrinkle: 0.025f);
            }

            return recipe;
        }

        /// <summary>引き出しと取っ手のある側が正面。</summary>
        private static FurnitureRecipe Table()
        {
            const int wood = 0, metal = 1;
            var recipe = new FurnitureRecipe("table", 0.6f, TableWood, Metal);
            recipe.Model("wooden_table_02", new Vector3(3.86f, 1.5f, 3.86f), "wood");
            recipe.FlatBox(wood, new Vector3(0f, 1.23f, -1.2f), new Vector3(1.6f, 0.28f, 1f), 5.5f, new Vector2(-0.4f, 0.01f));
            recipe.Box(metal, new Vector3(0f, 1.23f, -1.73f), new Vector3(0.6f, 0.05f, 0.08f), 0.02f);
            return recipe;
        }

        private static FurnitureRecipe Fridge()
        {
            const int paint = 0, metal = 1;
            var recipe = new FurnitureRecipe("fridge", 1f, FridgePaint, Metal);
            recipe.Box(metal, new Vector3(0f, 0.08f, 0.08f), new Vector3(1.76f, 0.16f, 1.6f), 0.03f);
            recipe.Box(metal, new Vector3(0f, 1.42f, -0.68f), new Vector3(1.78f, 2.5f, 0.14f), 0.02f);
            recipe.Box(paint, new Vector3(0f, 1.45f, 0.14f), new Vector3(1.86f, 2.68f, 1.56f), 0.07f);
            recipe.Box(paint, new Vector3(0f, 0.93f, -0.8f), new Vector3(1.86f, 1.62f, 0.22f), 0.07f);
            recipe.Box(paint, new Vector3(0f, 2.28f, -0.8f), new Vector3(1.86f, 1.0f, 0.22f), 0.07f);
            foreach (var (middle, length) in new[] { (1.3f, 0.7f), (2.12f, 0.5f) })
            {
                recipe.Box(metal, new Vector3(-0.72f, middle, -0.965f), new Vector3(0.05f, length, 0.03f), 0.012f);
                foreach (var end in new[] { -1f, 1f }) recipe.FlatBox(metal, new Vector3(-0.72f, middle + end * (length / 2f - 0.05f), -0.93f), new Vector3(0.03f, 0.04f, 0.05f));
            }

            // 扉の合わせ目の名札と、床ぎわの空気穴
            recipe.FlatBox(metal, new Vector3(0.6f, 2.6f, -0.912f), new Vector3(0.24f, 0.035f, 0.01f));
            for (var i = 0; i < 9; i++) recipe.FlatBox(paint, new Vector3(-0.64f + 0.16f * i, 0.06f, -0.725f), new Vector3(0.1f, 0.05f, 0.01f));
            return recipe;
        }

        /// <summary>先の細い脚と、引き出し 2 つの机。引き出しのある側に座る。</summary>
        private static FurnitureRecipe Desk()
        {
            const int wood = 0, metal = 1, paper = 2, red = 3, blue = 4;
            var recipe = new FurnitureRecipe("desk", 0.7f, DeskWood, Metal, Paper, BookRed, BookBlue);
            foreach (var x in new[] { -1.72f, 1.72f })
            {
                foreach (var z in new[] { -0.74f, 0.74f }) recipe.Lathe(wood, new Vector3(x, 0f, z), (0f, 0f), (0.04f, 0f), (0.075f, 1.2f));
            }

            recipe.Box(wood, new Vector3(0f, 1.3f, 0f), new Vector3(3.86f, 0.09f, 1.86f), 0.035f);
            recipe.Box(wood, new Vector3(0f, 1.41f, 0.88f), new Vector3(3.7f, 0.15f, 0.07f), 0.03f);
            recipe.Box(wood, new Vector3(0f, 1.14f, 0.03f), new Vector3(3.36f, 0.24f, 1.5f), 0.02f);
            foreach (var side in new[] { -1f, 1f })
            {
                recipe.Box(wood, new Vector3(side * 0.84f, 1.14f, -0.745f), new Vector3(1.64f, 0.21f, 0.05f), 0.015f);
                recipe.Lathe(metal, new Vector3(side * 0.84f, 0f, -0.8f), (0f, 1.11f), (0.03f, 1.115f), (0.036f, 1.14f), (0.03f, 1.165f), (0f, 1.17f));
            }

            BookRow.Stack(recipe, new[] { blue, red }, paper, new Vector3(-1.42f, 1.345f, 0.42f), new Vector3(0.62f, 0.07f, 0.46f));
            recipe.FlatBox(paper, new Vector3(0.05f, 1.35f, -0.3f), new Vector3(0.52f, 0.01f, 0.72f));
            recipe.FlatBox(paper, new Vector3(0.62f, 1.349f, -0.26f), new Vector3(0.52f, 0.008f, 0.72f));
            recipe.FlatBox(red, new Vector3(1.02f, 1.36f, -0.28f), new Vector3(0.022f, 0.022f, 0.42f));
            return recipe;
        }

        /// <summary>先の細い木の脚に、布の座面と、横木の背もたれ。</summary>
        private static FurnitureRecipe Chair()
        {
            const int cloth = 0, wood = 1;
            var recipe = new FurnitureRecipe("chair", 0.7f, ChairCloth, Wood);
            foreach (var x in new[] { -0.35f, 0.35f })
            {
                recipe.Lathe(wood, new Vector3(x, 0f, -0.35f), (0f, 0f), (0.028f, 0f), (0.045f, 0.74f));
                recipe.Lathe(wood, new Vector3(x, 0f, 0.37f), (0f, 0f), (0.028f, 0f), (0.045f, 0.74f), (0.034f, 1.4f), (0f, 1.41f));
                recipe.Box(wood, new Vector3(x, 0.7f, 0.01f), new Vector3(0.05f, 0.1f, 0.68f), 0.02f);
            }

            foreach (var z in new[] { -0.35f, 0.37f }) recipe.Box(wood, new Vector3(0f, 0.7f, z), new Vector3(0.66f, 0.1f, 0.05f), 0.02f);
            recipe.PipedCushion(cloth, new Vector3(0f, 0.8f, -0.03f), new Vector3(0.84f, 0.11f, 0.8f), 0.05f, 0.03f, wrinkle: 0.01f);
            recipe.Box(wood, new Vector3(0f, 1.36f, 0.36f), new Vector3(0.86f, 0.24f, 0.07f), 0.035f);
            recipe.Box(wood, new Vector3(0f, 1.08f, 0.37f), new Vector3(0.66f, 0.07f, 0.045f), 0.02f);
            return recipe;
        }

        /// <summary>細い脚に載せた 4 段の本棚。</summary>
        private static FurnitureRecipe Shelf()
        {
            const int wood = 0, paper = 1, red = 2, blue = 3, green = 4, yellow = 5, rows = 4;
            const float bottom = 0.32f, pitch = 0.6f;
            var books = new[] { paper, red, blue, green, yellow, paper };
            var recipe = new FurnitureRecipe("shelf", 1f, ShelfWood, Paper, BookRed, BookBlue, BookGreen, BookYellow);
            recipe.Legs(wood, 3.6f, 0.74f, 0.3f, 0.09f);
            foreach (var side in new[] { -1f, 1f }) recipe.Box(wood, new Vector3(side * 1.9f, 1.52f, 0f), new Vector3(0.08f, 2.48f, 0.88f), 0.025f);
            recipe.Box(wood, new Vector3(0f, 1.52f, 0.40f), new Vector3(3.76f, 2.4f, 0.04f), 0.01f);
            for (var row = 0; row <= rows; row++) recipe.Box(wood, new Vector3(0f, bottom + pitch * row, 0f), new Vector3(3.76f, 0.07f, 0.86f), 0.02f);
            recipe.Box(wood, new Vector3(0f, bottom + pitch * 2f, 0.01f), new Vector3(0.06f, pitch * rows, 0.8f), 0.015f);
            for (var row = 0; row < rows; row++)
            {
                var floor = bottom + pitch * row + 0.035f;
                BookRow.Stand(recipe, books, new Vector3(-1.84f, floor, -0.3f), new Vector3(row % 2 == 0 ? 1.74f : 1.1f, 0.46f, 0.62f), 10 + row);
                BookRow.Stand(recipe, books, new Vector3(0.05f, floor, -0.3f), new Vector3(row % 2 == 0 ? 0.9f : 1.72f, 0.46f, 0.62f), 20 + row);
            }

            // 空いた所に、寝かせた本と小さな花びんを置く
            BookRow.Stack(recipe, new[] { green, yellow, red }, paper, new Vector3(-0.38f, bottom + pitch + 0.035f, 0f), new Vector3(0.5f, 0.08f, 0.56f));
            BookRow.Stack(recipe, new[] { blue, paper }, paper, new Vector3(1.4f, bottom + 0.035f, 0f), new Vector3(0.6f, 0.09f, 0.56f));
            recipe.SmoothLathe(paper, new Vector3(1.4f, 0f, 0f), (0f, 1.555f), (0.1f, 1.555f), (0.17f, 1.64f), (0.18f, 1.72f), (0.12f, 1.83f), (0.06f, 1.88f), (0.06f, 1.94f), (0.075f, 1.96f), (0.05f, 1.96f), (0.045f, 1.88f));
            return recipe;
        }

        /// <summary>縁取りと房の付いた、うすい敷物。</summary>
        private static FurnitureRecipe Rug()
        {
            const int cloth = 0, edge = 1, tassels = 40;
            var recipe = new FurnitureRecipe("rug", 0.35f, RugCloth, Sheet);
            recipe.Box(edge, new Vector3(0f, 0.022f, 0f), new Vector3(4.66f, 0.044f, 3.86f), 0.02f);
            recipe.Box(cloth, new Vector3(0f, 0.029f, 0f), new Vector3(4.5f, 0.058f, 3.7f), 0.02f);
            for (var i = 0; i < tassels; i++)
            {
                var z = Mathf.Lerp(-1.88f, 1.88f, i / (tassels - 1f));
                foreach (var side in new[] { -1f, 1f }) recipe.FlatBox(edge, new Vector3(side * 2.38f, 0.012f, z), new Vector3(0.12f, 0.016f, 0.04f));
            }

            return recipe;
        }

        private static FurnitureRecipe Plant()
        {
            const int pot = 0, leaf = 1, soil = 2, leaves = 16;
            var recipe = new FurnitureRecipe("plant", 0.8f, PlantPot, Leaf, Soil);
            recipe.Lathe(pot, (0f, 0f), (0.3f, 0f), (0.32f, 0.04f), (0.21f, 0.05f), (0.27f, 0.42f), (0.29f, 0.42f), (0.29f, 0.48f), (0.25f, 0.48f), (0.24f, 0.4f));
            recipe.Lathe(soil, (0.25f, 0.42f), (0f, 0.43f));
            recipe.Lathe(soil, (0.025f, 0.4f), (0.014f, 1.22f), (0f, 1.23f));
            for (var i = 0; i < leaves; i++)
            {
                // 葉は下ほど大きく、茎のまわりに少しずつ向きを変えて付く
                var t = i / (leaves - 1f);
                recipe.BroadLeaf(leaf, Mathf.Lerp(0.52f, 1.18f, t), 137.5f * i, Mathf.Lerp(0.47f, 0.22f, t * t), Mathf.Lerp(0.14f, 0.24f, t), Mathf.Lerp(0.3f, 0.17f, t));
            }

            return recipe;
        }

        /// <summary>床に置く、かさ付きのランプ。</summary>
        private static FurnitureRecipe Lamp()
        {
            const int shade = 0, metal = 1, wood = 2;
            var recipe = new FurnitureRecipe("lamp", 0.7f, LampShade, Metal, Wood);
            recipe.Lathe(metal, (0f, 0f), (0.32f, 0f), (0.33f, 0.02f), (0.32f, 0.05f), (0.06f, 0.07f), (0.05f, 0.16f), (0f, 0.16f));
            recipe.Lathe(wood, (0.034f, 0.15f), (0.028f, 1.86f));
            recipe.Lathe(metal, (0.045f, 1.84f), (0.045f, 2.0f), (0.015f, 2.02f), (0.015f, 2.72f), (0.03f, 2.73f), (0f, 2.77f));
            recipe.Lathe(shade, (0.44f, 1.95f), (0.458f, 1.95f), (0.456f, 1.99f), (0.446f, 1.99f), (0.306f, 2.66f), (0.314f, 2.66f), (0.31f, 2.7f), (0f, 2.7f));
            recipe.Lathe(shade, (0.29f, 2.68f), (0.44f, 1.95f));
            return recipe;
        }

        private static FurnitureRecipe Cushion()
        {
            const int cloth = 0;
            var recipe = new FurnitureRecipe("cushion", 0.8f, CushionCloth);
            recipe.Box(cloth, new Vector3(0f, 0.17f, 0f), new Vector3(0.88f, 0.2f, 0.88f), 0.09f, 0.07f, wrinkle: 0.03f);
            return recipe;
        }
    }
}
