using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>
    /// 家具の形。単位はマス（約 40 cm）で、原点は床の中央、正面は Z の負の向き。
    /// 大きさは furniture.json のマス数から隣との隙間を引いたもの、高さは FurnitureShape に合わせる。
    /// </summary>
    internal sealed class FurnitureRecipe
    {
        private readonly MeshDraft draft = new MeshDraft();

        private FurnitureRecipe(string furnitureId, float shadowStrength, params LookMaterial[] materials)
        {
            FurnitureId = furnitureId;
            ShadowStrength = shadowStrength;
            Materials = materials;
        }

        public static IEnumerable<FurnitureRecipe> All => new[] { Bed(), Sofa(), Table(), Fridge(), Rug(), Plant(), Lamp(), Cushion() };

        public string FurnitureId { get; }

        public float ShadowStrength { get; }

        /// <summary>先頭が、色替えで変える部分。</summary>
        public IReadOnlyList<LookMaterial> Materials { get; }

        public Mesh ToMesh() => draft.ToMesh(FurnitureId);

        /// <summary>頭は左、奥に低い背板。手前の長い辺から寝起きする。</summary>
        private static FurnitureRecipe Bed()
        {
            const int cover = 0, sheet = 1, wood = 2;
            var recipe = new FurnitureRecipe("bed", 1f, LookMaterial.BedCover, LookMaterial.Sheet, LookMaterial.Wood);
            recipe.Legs(wood, 4.5f, 2.5f, 0.2f, 0.16f);
            recipe.Box(wood, new Vector3(0f, 0.32f, 0f), new Vector3(4.86f, 0.28f, 2.86f), 0.05f);
            recipe.Box(wood, new Vector3(-2.36f, 0.82f, 0f), new Vector3(0.14f, 1.3f, 2.86f), 0.05f);
            recipe.Box(wood, new Vector3(0f, 0.6f, 1.37f), new Vector3(4.86f, 0.74f, 0.12f), 0.05f);
            recipe.Box(sheet, new Vector3(0.05f, 0.66f, -0.06f), new Vector3(4.62f, 0.44f, 2.66f), 0.13f);
            recipe.Box(sheet, new Vector3(-1.75f, 1.0f, 0.6f), new Vector3(0.82f, 0.3f, 1.12f), 0.14f, 0.1f);
            recipe.Box(sheet, new Vector3(-1.75f, 1.0f, -0.7f), new Vector3(0.82f, 0.3f, 1.12f), 0.14f, 0.1f);
            recipe.Box(cover, new Vector3(0.8f, 0.9f, -0.07f), new Vector3(3.16f, 0.2f, 2.74f), 0.1f, 0.07f);
            recipe.Box(cover, new Vector3(0.8f, 0.66f, -1.38f), new Vector3(3.16f, 0.56f, 0.1f), 0.05f);
            recipe.Box(cover, new Vector3(2.36f, 0.66f, -0.07f), new Vector3(0.1f, 0.56f, 2.72f), 0.05f);
            recipe.Box(sheet, new Vector3(-0.86f, 0.98f, -0.07f), new Vector3(0.5f, 0.16f, 2.76f), 0.08f);
            return recipe;
        }

        private static FurnitureRecipe Sofa()
        {
            const int cloth = 0, wood = 1;
            var recipe = new FurnitureRecipe("sofa", 1f, LookMaterial.SofaCloth, LookMaterial.Wood);
            recipe.Legs(wood, 5.4f, 1.5f, 0.22f, 0.16f);
            recipe.Box(wood, new Vector3(0f, 0.29f, 0f), new Vector3(5.8f, 0.16f, 1.8f), 0.04f);
            foreach (var side in new[] { -1f, 1f })
            {
                recipe.Box(cloth, new Vector3(side * 2.7f, 0.7f, 0f), new Vector3(0.46f, 0.72f, 1.86f), 0.13f, 0.02f);
                recipe.Box(cloth, new Vector3(side * 1.235f, 0.58f, -0.18f), new Vector3(2.45f, 0.48f, 1.46f), 0.13f, 0.05f);
                recipe.Box(cloth, new Vector3(side * 1.235f, 1.06f, 0.36f), new Vector3(2.36f, 0.72f, 0.4f), 0.16f, 0.06f, 10f);
            }

            recipe.Box(cloth, new Vector3(0f, 0.85f, 0.73f), new Vector3(5.4f, 1.02f, 0.4f), 0.12f);
            return recipe;
        }

        /// <summary>引き出しと取っ手のある側が正面。</summary>
        private static FurnitureRecipe Table()
        {
            const int wood = 0, metal = 1;
            var recipe = new FurnitureRecipe("table", 0.6f, LookMaterial.TableWood, LookMaterial.Metal);
            recipe.Legs(wood, 3.4f, 3.4f, 1.38f, 0.24f);
            recipe.Box(wood, new Vector3(0f, 1.43f, 0f), new Vector3(3.86f, 0.14f, 3.86f), 0.05f);
            foreach (var side in new[] { -1f, 1f })
            {
                recipe.Box(wood, new Vector3(0f, 1.22f, side * 1.66f), new Vector3(3.3f, 0.28f, 0.1f), 0.02f);
                recipe.Box(wood, new Vector3(side * 1.66f, 1.22f, 0f), new Vector3(0.1f, 0.28f, 3.3f), 0.02f);
            }

            recipe.Box(wood, new Vector3(0f, 1.22f, -1.73f), new Vector3(1.6f, 0.24f, 0.08f), 0.02f);
            recipe.Box(metal, new Vector3(0f, 1.22f, -1.8f), new Vector3(0.6f, 0.05f, 0.08f), 0.02f);
            return recipe;
        }

        private static FurnitureRecipe Fridge()
        {
            const int paint = 0, metal = 1;
            var recipe = new FurnitureRecipe("fridge", 1f, LookMaterial.FridgePaint, LookMaterial.Metal);
            recipe.Box(metal, new Vector3(0f, 0.08f, 0.08f), new Vector3(1.76f, 0.16f, 1.6f), 0.03f);
            recipe.Box(metal, new Vector3(0f, 1.42f, -0.68f), new Vector3(1.78f, 2.5f, 0.14f), 0.02f);
            recipe.Box(paint, new Vector3(0f, 1.45f, 0.14f), new Vector3(1.86f, 2.68f, 1.56f), 0.07f);
            recipe.Box(paint, new Vector3(0f, 0.93f, -0.8f), new Vector3(1.86f, 1.62f, 0.22f), 0.07f);
            recipe.Box(paint, new Vector3(0f, 2.28f, -0.8f), new Vector3(1.86f, 1.0f, 0.22f), 0.07f);
            recipe.Box(metal, new Vector3(-0.7f, 1.32f, -0.925f), new Vector3(0.07f, 0.62f, 0.05f), 0.02f);
            recipe.Box(metal, new Vector3(-0.7f, 2.1f, -0.925f), new Vector3(0.07f, 0.44f, 0.05f), 0.02f);
            return recipe;
        }

        /// <summary>縁取りの付いた、うすい敷物。</summary>
        private static FurnitureRecipe Rug()
        {
            const int cloth = 0, edge = 1;
            var recipe = new FurnitureRecipe("rug", 0.35f, LookMaterial.RugCloth, LookMaterial.Sheet);
            recipe.Box(edge, new Vector3(0f, 0.022f, 0f), new Vector3(4.86f, 0.044f, 3.86f), 0.02f);
            recipe.Box(cloth, new Vector3(0f, 0.029f, 0f), new Vector3(4.5f, 0.058f, 3.5f), 0.02f);
            return recipe;
        }

        private static FurnitureRecipe Plant()
        {
            const int pot = 0, leaf = 1, soil = 2;
            var recipe = new FurnitureRecipe("plant", 0.8f, LookMaterial.PlantPot, LookMaterial.Leaf, LookMaterial.Metal);
            recipe.Lathe(pot, (0f, 0f), (0.2f, 0f), (0.29f, 0.46f), (0.25f, 0.46f), (0.24f, 0.4f));
            recipe.Lathe(soil, (0.25f, 0.41f), (0f, 0.41f));
            for (var i = 0; i < 8; i++) recipe.Leaf(leaf, 45f * i, 0.44f, i % 2 == 0 ? 0.55f : 0.78f, 0.24f);
            for (var i = 0; i < 5; i++) recipe.Leaf(leaf, 72f * i + 20f, 0.2f, 1.02f, 0.2f);
            return recipe;
        }

        /// <summary>床に置く、かさ付きのランプ。</summary>
        private static FurnitureRecipe Lamp()
        {
            const int shade = 0, metal = 1;
            var recipe = new FurnitureRecipe("lamp", 0.7f, LookMaterial.LampShade, LookMaterial.Metal);
            recipe.Lathe(metal, (0f, 0f), (0.32f, 0f), (0.32f, 0.05f), (0.035f, 0.08f), (0.035f, 2.5f));
            recipe.Lathe(shade, (0.4f, 1.95f), (0.45f, 1.95f), (0.3f, 2.7f), (0f, 2.7f));
            recipe.Lathe(shade, (0.29f, 2.68f), (0.44f, 1.95f));
            return recipe;
        }

        private static FurnitureRecipe Cushion()
        {
            const int cloth = 0;
            var recipe = new FurnitureRecipe("cushion", 0.8f, LookMaterial.CushionCloth);
            recipe.Box(cloth, new Vector3(0f, 0.17f, 0f), new Vector3(0.88f, 0.2f, 0.88f), 0.09f, 0.07f);
            return recipe;
        }

        private void Legs(int slot, float width, float depth, float height, float thickness)
        {
            foreach (var x in new[] { -1f, 1f })
            {
                foreach (var z in new[] { -1f, 1f })
                {
                    var inset = new Vector3(x * (width - thickness) / 2f, height / 2f, z * (depth - thickness) / 2f);
                    Box(slot, inset, new Vector3(thickness, height, thickness), 0.03f);
                }
            }
        }

        private void Lathe(int slot, params (float Radius, float Height)[] profile)
        {
            LatheShape.AddTo(draft, slot, Materials[slot].Pattern.Size, profile.Select(point => new Vector2(point.Radius, point.Height)).ToList());
        }

        private void Leaf(int slot, float direction, float reach, float rise, float width)
        {
            new LeafShape(Vector3.up * 0.4f, direction, reach, rise, width).AddTo(draft, slot, Materials[slot].Pattern.Size);
        }

        private void Box(int slot, Vector3 center, Vector3 size, float radius, float puff = 0f, float tilt = 0f)
        {
            new RoundedBox(center, size, radius, puff, tilt).AddTo(draft, slot, Materials[slot].Pattern.Size);
        }
    }
}
