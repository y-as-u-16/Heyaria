using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>ホテル風の家具。黒いオークと真ちゅう色の金具に、角ばった形。</summary>
    internal static class HotelFurniture
    {
        private static readonly LookMaterial BedCover = LookMaterial.Cloth("Bed Cover", LookPattern.BedLinen, 0x5B5A5A);
        private static readonly LookMaterial Sheet = LookMaterial.Cloth("Sheet", LookPattern.BedLinen, 0xEDE9E3);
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
        private static readonly LookMaterial Leaf = new LookMaterial("Leaf", LookPattern.BroadLeaf, 0x4B6A45, 0.45f);
        private static readonly LookMaterial DeskWood = new LookMaterial("Desk Wood", LookPattern.BlackOak, 0x7A5638, 0.45f);
        private static readonly LookMaterial ShelfWood = new LookMaterial("Shelf Wood", LookPattern.BlackOak, 0x7A5638, 0.45f);
        private static readonly LookMaterial ChairCloth = LookMaterial.Cloth("Chair Cloth", LookPattern.JoggingMelange, 0x5B5A5A);
        private static readonly LookMaterial DeskMat = new LookMaterial("Desk Mat", LookPattern.Plain, 0x2F2C2A, 0.35f);
        private static readonly LookMaterial Paper = new LookMaterial("Paper", LookPattern.Plain, 0xEDE8DC, 0.1f);
        private static readonly LookMaterial BookGray = new LookMaterial("Book Gray", LookPattern.Plain, 0x4C4A48, 0.25f);
        private static readonly LookMaterial BookTan = new LookMaterial("Book Tan", LookPattern.Plain, 0xA98B68, 0.25f);
        private static readonly LookMaterial BookNavy = new LookMaterial("Book Navy", LookPattern.Plain, 0x37424F, 0.25f);

        public static IReadOnlyList<FurnitureRecipe> All() => new[] { Bed(), Sofa(), Table(), Fridge(), Desk(), Chair(), Shelf(), Rug(), Plant(), Lamp(), Cushion(), WasherShape.Create(FridgePaint, Brass, 0.04f) };

        /// <summary>縦に割った布張りの背もたれと、足元に掛けた布。色替えは、掛け布と小さい枕に効く。</summary>
        private static FurnitureRecipe Bed()
        {
            const int cover = 0, sheet = 1, wood = 2, headboard = 3, panels = 7;
            const float panelWidth = 2.86f / panels;
            var recipe = new FurnitureRecipe("bed", 1f, BedCover, Sheet, Wood, Headboard);
            recipe.Box(wood, new Vector3(0.06f, 0.08f, 0f), new Vector3(4.5f, 0.16f, 2.5f), 0.02f);
            // 手前と足元は、掛け布団が外側に垂れる分だけ台を引っ込める
            recipe.Box(wood, new Vector3(-0.06f, 0.3f, 0.055f), new Vector3(4.72f, 0.28f, 2.73f), 0.03f);
            recipe.Box(wood, new Vector3(0.01f, 0.62f, 1.38f), new Vector3(4.84f, 0.8f, 0.1f), 0.03f);
            recipe.Box(wood, new Vector3(-2.4f, 0.74f, 0f), new Vector3(0.06f, 1.4f, 2.84f), 0.02f);
            for (var i = 0; i < panels; i++)
            {
                recipe.Box(headboard, new Vector3(-2.26f, 0.93f, panelWidth * (i - (panels - 1) / 2f)), new Vector3(0.24f, 1.04f, panelWidth - 0.004f), 0.11f);
            }

            recipe.Box(sheet, new Vector3(0.04f, 0.64f, 0.015f), new Vector3(4.48f, 0.46f, 2.57f), 0.065f);
            recipe.Drape(sheet, new DrapedCloth { Head = -0.9f, Foot = 2.36f, Front = -1.37f, Back = 1.31f, Top = 0.95f, FrontDrop = 0.6f, FootDrop = 0.6f, Puff = 0.04f, Wrinkle = 0.09f, Fold = 0.04f });
            recipe.Drape(sheet, new DrapedCloth { Head = -1.06f, Foot = -0.58f, Front = -1.39f, Back = 1.32f, Top = 0.975f, EndRadius = 0.06f, FrontDrop = 0.52f, Puff = 0.04f, Wrinkle = 0.09f, Fold = 0.04f });
            foreach (var z in new[] { -0.7f, 0.58f })
            {
                recipe.PipedCushion(sheet, new Vector3(-1.72f, 1.0f, z), new Vector3(0.76f, 0.26f, 1.16f), 0.12f, 0.1f, wrinkle: 0.05f, leastSteps: 1);
                recipe.PipedCushion(cover, new Vector3(-1.2f, 1.1f, z * 0.8f), new Vector3(0.44f, 0.22f, 0.78f), 0.1f, 0.06f, wrinkle: 0.03f, leastSteps: 1);
            }

            // しわとふくらみを掛け布団とそろえると、下の布が突き抜けない
            recipe.Drape(cover, new DrapedCloth { Head = 0.8f, Foot = 2.02f, Front = -1.395f, Back = 1.32f, Top = 0.975f, EndRadius = 0.03f, FrontDrop = 0.66f, Puff = 0.04f, Wrinkle = 0.09f, Fold = 0.04f });
            return recipe;
        }

        /// <summary>真ちゅう色の細い脚と台に、箱形のクッションを 3 つずつ並べたソファ。</summary>
        private static FurnitureRecipe Sofa()
        {
            const int cloth = 0, brass = 1;
            var recipe = new FurnitureRecipe("sofa", 1f, SofaCloth, Brass);
            foreach (var x in new[] { -2.7f, 0f, 2.7f })
            {
                foreach (var z in new[] { -0.72f, 0.72f }) recipe.Lathe(brass, new Vector3(x, 0f, z), (0f, 0f), (0.045f, 0f), (0.05f, 0.012f), (0.032f, 0.03f), (0.032f, 0.22f));
            }

            recipe.Box(brass, new Vector3(0f, 0.225f, 0f), new Vector3(5.74f, 0.035f, 1.72f), 0.01f);
            recipe.Box(cloth, new Vector3(0f, 0.39f, 0f), new Vector3(5.8f, 0.3f, 1.84f), 0.07f);
            recipe.Box(cloth, new Vector3(0f, 0.9f, 0.77f), new Vector3(5.8f, 0.94f, 0.3f), 0.09f);
            foreach (var side in new[] { -1f, 1f }) recipe.Box(cloth, new Vector3(side * 2.77f, 0.74f, 0f), new Vector3(0.3f, 0.66f, 1.86f), 0.1f, wrinkle: 0.012f, leastSteps: 1);
            for (var i = -1; i <= 1; i++)
            {
                recipe.PipedCushion(cloth, new Vector3(i * 1.74f, 0.69f, -0.16f), new Vector3(1.71f, 0.3f, 1.5f), 0.09f, 0.05f, wrinkle: 0.025f, leastSteps: 1);
                recipe.PipedCushion(cloth, new Vector3(i * 1.74f, 1.12f, 0.46f), new Vector3(1.68f, 0.32f, 0.64f), 0.11f, 0.07f, tilt: -80f, wrinkle: 0.03f, leastSteps: 1);
            }

            return recipe;
        }

        /// <summary>板の脚と、真ちゅう色の縁と細い線。引き出しと取っ手のある側が正面。</summary>
        private static FurnitureRecipe Table()
        {
            const int wood = 0, brass = 1;
            var recipe = new FurnitureRecipe("table", 0.7f, TableWood, Brass);
            recipe.Box(wood, new Vector3(0f, 1.41f, 0f), new Vector3(3.86f, 0.15f, 3.86f), 0.03f);
            recipe.Box(brass, new Vector3(0f, 1.32f, 0f), new Vector3(3.8f, 0.04f, 3.8f), 0.01f);
            foreach (var side in new[] { -1f, 1f })
            {
                recipe.FlatBox(brass, new Vector3(side * 1.72f, 1.489f, 0f), new Vector3(0.022f, 0.01f, 3.462f));
                recipe.FlatBox(brass, new Vector3(0f, 1.488f, side * 1.72f), new Vector3(3.462f, 0.01f, 0.022f));
                recipe.Box(wood, new Vector3(side * 1.6f, 0.68f, 0f), new Vector3(0.18f, 1.26f, 3.3f), 0.03f);
                recipe.Box(brass, new Vector3(side * 1.6f, 0.035f, 0f), new Vector3(0.2f, 0.07f, 3.32f), 0.015f);
                // 引き出しは 2 つに分け、間に影の落ちるすき間を空ける
                recipe.Box(wood, new Vector3(side * 0.745f, 1.17f, -1.66f), new Vector3(1.45f, 0.24f, 0.08f), 0.015f);
                recipe.Box(brass, new Vector3(side * 0.745f, 1.17f, -1.755f), new Vector3(0.5f, 0.035f, 0.035f), 0.012f);
                foreach (var end in new[] { -0.2f, 0.2f }) recipe.FlatBox(brass, new Vector3(side * 0.745f + end, 1.17f, -1.72f), new Vector3(0.025f, 0.025f, 0.06f));
            }

            recipe.Box(wood, new Vector3(0f, 0.75f, 0.2f), new Vector3(3.1f, 1.1f, 0.12f), 0.02f);
            recipe.FlatBox(wood, new Vector3(0f, 1.17f, -1.2f), new Vector3(3.02f, 0.26f, 0.8f));
            return recipe;
        }

        private static FurnitureRecipe Fridge()
        {
            const int paint = 0, brass = 1, dark = 2;
            var recipe = new FurnitureRecipe("fridge", 1f, FridgePaint, Brass, Soil);
            recipe.Box(dark, new Vector3(0f, 0.08f, 0.08f), new Vector3(1.76f, 0.16f, 1.6f), 0.03f);
            recipe.Box(dark, new Vector3(0f, 1.42f, -0.68f), new Vector3(1.78f, 2.5f, 0.14f), 0.02f);
            recipe.Box(paint, new Vector3(0f, 1.45f, 0.14f), new Vector3(1.86f, 2.68f, 1.56f), 0.04f);
            recipe.Box(paint, new Vector3(0f, 0.93f, -0.8f), new Vector3(1.86f, 1.62f, 0.22f), 0.04f);
            recipe.Box(paint, new Vector3(0f, 2.28f, -0.8f), new Vector3(1.86f, 1.0f, 0.22f), 0.04f);
            foreach (var (middle, length) in new[] { (1.14f, 1.0f), (2.24f, 0.74f) })
            {
                recipe.Box(brass, new Vector3(-0.74f, middle, -0.968f), new Vector3(0.045f, length, 0.03f), 0.012f);
                foreach (var end in new[] { -1f, 1f }) recipe.FlatBox(brass, new Vector3(-0.74f, middle + end * (length / 2f - 0.06f), -0.93f), new Vector3(0.028f, 0.04f, 0.05f));
            }

            // 扉の合わせ目の名札と、床ぎわの空気穴
            recipe.FlatBox(brass, new Vector3(0.6f, 2.62f, -0.912f), new Vector3(0.22f, 0.03f, 0.01f));
            for (var i = 0; i < 9; i++) recipe.FlatBox(paint, new Vector3(-0.64f + 0.16f * i, 0.06f, -0.725f), new Vector3(0.1f, 0.05f, 0.01f));
            return recipe;
        }

        /// <summary>真ちゅう色の枠に黒いオークの天板を載せ、革のマットを敷いた机。引き出しのある側に座る。</summary>
        private static FurnitureRecipe Desk()
        {
            const int wood = 0, brass = 1, mat = 2, paper = 3, gray = 4;
            var recipe = new FurnitureRecipe("desk", 0.7f, DeskWood, Brass, DeskMat, Paper, BookGray);
            foreach (var side in new[] { -1f, 1f })
            {
                foreach (var z in new[] { -0.84f, 0.84f }) recipe.Box(brass, new Vector3(side * 1.84f, 0.62f, z), new Vector3(0.07f, 1.24f, 0.07f), 0.012f);
                recipe.Box(brass, new Vector3(side * 1.84f, 0.035f, 0f), new Vector3(0.07f, 0.07f, 1.64f), 0.012f);
                recipe.Box(wood, new Vector3(side * 0.93f, 1.16f, -0.83f), new Vector3(1.7f, 0.22f, 0.06f), 0.012f);
                recipe.Box(brass, new Vector3(side * 0.93f, 1.16f, -0.9f), new Vector3(0.5f, 0.03f, 0.03f), 0.01f);
                foreach (var end in new[] { -0.2f, 0.2f }) recipe.FlatBox(brass, new Vector3(side * 0.93f + end, 1.16f, -0.87f), new Vector3(0.022f, 0.022f, 0.05f));
            }

            recipe.Box(wood, new Vector3(0f, 1.16f, 0.03f), new Vector3(3.6f, 0.24f, 1.66f), 0.015f);
            recipe.Box(brass, new Vector3(0f, 1.295f, 0f), new Vector3(3.84f, 0.035f, 1.84f), 0.01f);
            recipe.Box(wood, new Vector3(0f, 1.36f, 0f), new Vector3(3.88f, 0.1f, 1.88f), 0.02f);
            recipe.Box(mat, new Vector3(0f, 1.415f, -0.3f), new Vector3(1.7f, 0.02f, 1.04f), 0.01f);
            recipe.FlatBox(paper, new Vector3(-0.1f, 1.43f, -0.3f), new Vector3(0.56f, 0.012f, 0.74f));
            recipe.FlatBox(brass, new Vector3(0.36f, 1.435f, -0.3f), new Vector3(0.02f, 0.02f, 0.4f));
            BookRow.Stack(recipe, new[] { gray }, paper, new Vector3(-1.38f, 1.41f, 0.36f), new Vector3(0.7f, 0.07f, 0.52f));
            recipe.Box(brass, new Vector3(1.4f, 1.425f, 0.42f), new Vector3(0.6f, 0.03f, 0.4f), 0.012f);
            return recipe;
        }

        /// <summary>座面と、横まで包む背もたれを布で張ったいす。</summary>
        private static FurnitureRecipe Chair()
        {
            const int cloth = 0, brass = 1;
            var recipe = new FurnitureRecipe("chair", 0.7f, ChairCloth, Brass);
            foreach (var x in new[] { -0.35f, 0.35f })
            {
                foreach (var z in new[] { -0.35f, 0.35f }) recipe.Lathe(brass, new Vector3(x, 0f, z), (0f, 0f), (0.02f, 0f), (0.034f, 0.56f));
                recipe.Box(cloth, new Vector3(x * 1.13f, 0.93f, 0.1f), new Vector3(0.1f, 0.5f, 0.68f), 0.045f);
            }

            recipe.Box(brass, new Vector3(0f, 0.56f, 0f), new Vector3(0.82f, 0.03f, 0.82f), 0.01f);
            recipe.Box(cloth, new Vector3(0f, 0.64f, 0f), new Vector3(0.86f, 0.14f, 0.88f), 0.05f);
            recipe.PipedCushion(cloth, new Vector3(0f, 0.78f, -0.07f), new Vector3(0.68f, 0.16f, 0.74f), 0.07f, 0.03f, wrinkle: 0.012f);
            recipe.Box(cloth, new Vector3(0f, 1.05f, 0.39f), new Vector3(0.88f, 0.84f, 0.11f), 0.05f);
            for (var i = -1; i <= 1; i++) recipe.Box(cloth, new Vector3(i * 0.225f, 1.14f, 0.32f), new Vector3(0.222f, 0.58f, 0.09f), 0.045f);
            return recipe;
        }

        /// <summary>真ちゅう色の枠に黒いオークの棚板を渡し、下を扉にした本棚。</summary>
        private static FurnitureRecipe Shelf()
        {
            const int wood = 0, brass = 1, paper = 2, gray = 3, tan = 4, navy = 5, rows = 3, bays = 3;
            const float bottom = 0.86f, pitch = 0.62f, bayWidth = 1.24f;
            var books = new[] { paper, gray, tan, navy, gray };
            var recipe = new FurnitureRecipe("shelf", 1f, ShelfWood, Brass, Paper, BookGray, BookTan, BookNavy);
            foreach (var x in new[] { -1.91f, 1.91f })
            {
                foreach (var z in new[] { -0.4f, 0.4f }) recipe.Box(brass, new Vector3(x, 1.38f, z), new Vector3(0.06f, 2.76f, 0.06f), 0.01f);
                for (var row = 0; row <= rows; row++) recipe.FlatBox(brass, new Vector3(x, bottom + pitch * row, 0f), new Vector3(0.04f, 0.04f, 0.74f));
            }

            recipe.Box(wood, new Vector3(0f, 0.48f, 0.02f), new Vector3(3.74f, 0.74f, 0.8f), 0.015f);
            recipe.Box(wood, new Vector3(0f, 1.78f, 0.4f), new Vector3(3.76f, 1.88f, 0.03f), 0.01f);
            for (var row = 0; row <= rows; row++) recipe.Box(wood, new Vector3(0f, bottom + pitch * row, 0f), new Vector3(3.78f, 0.07f, 0.86f), 0.015f);
            for (var bay = 0; bay < bays; bay++)
            {
                var middle = (bay - 1) * bayWidth;
                recipe.Box(wood, new Vector3(middle, 0.48f, -0.4f), new Vector3(bayWidth - 0.02f, 0.68f, 0.05f), 0.01f);
                recipe.Box(brass, new Vector3(middle + 0.48f, 0.56f, -0.435f), new Vector3(0.025f, 0.3f, 0.02f), 0.008f);
                for (var row = 0; row < rows; row++)
                {
                    // 本で埋めつくさず、1 段おきに置き物のための場所を残す
                    var isOpen = (bay + row) % 2 == 1;
                    var floor = bottom + pitch * row + 0.035f;
                    BookRow.Stand(recipe, books, new Vector3(middle - 0.58f, floor, -0.3f), new Vector3(isOpen ? 0.5f : 1.14f, 0.46f, 0.62f), 30 + bay * rows + row);
                    if (isOpen) BookRow.Stack(recipe, new[] { tan, gray }, paper, new Vector3(middle + 0.26f, floor, 0f), new Vector3(0.52f, 0.08f, 0.56f));
                }
            }

            recipe.SmoothLathe(brass, new Vector3(0.26f, 0f, 0f), (0.06f, 1.055f), (0.03f, 1.09f), (0.09f, 1.15f), (0.11f, 1.21f), (0.09f, 1.27f), (0.03f, 1.31f), (0f, 1.32f));
            return recipe;
        }

        /// <summary>太い縁取りの内側に、細い線を 1 本回したラグ。</summary>
        private static FurnitureRecipe Rug()
        {
            const int cloth = 0, edge = 1;
            var recipe = new FurnitureRecipe("rug", 0.35f, RugCloth, RugEdge);
            recipe.Tier(edge, 4.86f, 3.86f, 0.044f);
            recipe.Tier(cloth, 4.6f, 3.6f, 0.05f);
            recipe.Tier(edge, 4.24f, 3.24f, 0.054f);
            recipe.Tier(cloth, 4.18f, 3.18f, 0.058f);
            return recipe;
        }

        /// <summary>つやのある大きな葉を、背の高い幹の上に集めた鉢植え。</summary>
        private static FurnitureRecipe Plant()
        {
            const int pot = 0, leaf = 1, soil = 2, leaves = 18;
            var recipe = new FurnitureRecipe("plant", 0.8f, PlantPot, Leaf, Soil);
            recipe.Lathe(pot, (0f, 0f), (0.25f, 0f), (0.262f, 0.012f), (0.29f, 0.5f), (0.282f, 0.512f), (0.262f, 0.512f), (0.255f, 0.5f), (0.25f, 0.43f));
            recipe.Lathe(soil, (0.255f, 0.45f), (0f, 0.46f));
            recipe.Lathe(soil, (0.03f, 0.44f), (0.022f, 0.8f), (0.012f, 1.26f), (0f, 1.27f));
            for (var i = 0; i < leaves; i++)
            {
                // 葉は幹のまわりに少しずつ向きを変えて付き、上ほど立つ
                var t = i / (leaves - 1f);
                recipe.BroadLeaf(leaf, Mathf.Lerp(0.66f, 1.22f, t), 137.5f * i, Mathf.Lerp(0.48f, 0.2f, t * t), Mathf.Lerp(0.1f, 0.26f, t), Mathf.Lerp(0.27f, 0.15f, t));
            }

            return recipe;
        }

        /// <summary>まっすぐな筒のかさを付けた、床に置くランプ。</summary>
        private static FurnitureRecipe Lamp()
        {
            const int shade = 0, brass = 1;
            var recipe = new FurnitureRecipe("lamp", 0.7f, LampShade, Brass);
            recipe.Lathe(brass, (0f, 0f), (0.3f, 0f), (0.31f, 0.012f), (0.31f, 0.04f), (0.295f, 0.055f), (0.05f, 0.07f), (0.04f, 0.1f), (0.022f, 0.115f), (0.022f, 1.1f), (0.032f, 1.11f), (0.032f, 1.17f), (0.022f, 1.18f), (0.022f, 2.72f), (0.035f, 2.73f), (0.035f, 2.75f), (0f, 2.77f));
            recipe.Lathe(shade, (0.42f, 1.95f), (0.446f, 1.95f), (0.446f, 1.985f), (0.436f, 1.985f), (0.412f, 2.665f), (0.42f, 2.665f), (0.42f, 2.7f), (0f, 2.7f));
            recipe.Lathe(shade, (0.4f, 2.68f), (0.425f, 1.95f));
            // かさの下に下がる、明かりのひも
            recipe.Lathe(brass, new Vector3(0.12f, 0f, -0.1f), (0f, 1.72f), (0.014f, 1.73f), (0.014f, 1.76f), (0.004f, 1.77f), (0.004f, 2.2f));
            return recipe;
        }

        private static FurnitureRecipe Cushion()
        {
            const int cloth = 0;
            var recipe = new FurnitureRecipe("cushion", 0.8f, CushionCloth);
            recipe.PipedCushion(cloth, new Vector3(0f, 0.17f, 0f), new Vector3(0.88f, 0.2f, 0.88f), 0.09f, 0.07f, wrinkle: 0.03f);
            return recipe;
        }
    }
}
