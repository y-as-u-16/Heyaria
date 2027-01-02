using System;
using Heyaria.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Heyaria.View
{
    /// <summary>家具の見た目を組み立てる。一覧に見た目の無い家具は、正面に帯の付いた箱にする。</summary>
    internal sealed class FurnitureBuilder : IDisposable
    {
        // 隣り合う家具の境目が見えるように、マスより少し小さく描く
        private const float Gap = 0.05f;
        private const float FrontWidthRatio = 0.6f;
        private const float FrontThickness = 0.22f;
        private const float FrontRise = 0.04f;

        private readonly FurnitureModelCatalog models;
        private readonly BlockFactory blocks;
        private readonly Mesh cube;
        private readonly Material shadowMaterial;
        private readonly ProblemMaterials problems = new ProblemMaterials();
        private readonly PaintMaterials paints = new PaintMaterials();

        public FurnitureBuilder(FurnitureModelCatalog models, BlockFactory blocks, Mesh cube, Material shadowMaterial)
        {
            this.models = models;
            this.blocks = blocks;
            this.cube = cube;
            this.shadowMaterial = shadowMaterial;
            Solids = new FurnitureSolids(models);
        }

        /// <summary>作る家具の、立体の形。</summary>
        public FurnitureSolids Solids { get; }

        /// <param name="furniture">家具の種類。</param>
        /// <param name="boxColor">見た目も色も無い家具を、箱で描くときの色。</param>
        /// <param name="parent">家具の足元。</param>
        public FurnitureBody Build(Furniture furniture, Color boxColor, Transform parent)
        {
            var model = models == null ? null : models.Find(furniture.Id);
            if (model == null) return new FurnitureBody(CreateBox(furniture, boxColor, parent), Color.white, CreateShadow(furniture, 1f, parent), problems, paints);

            var body = Object.Instantiate(model, parent, false).Body;
            return new FurnitureBody(body, model.PatternAverage, CreateShadow(furniture, model.ShadowStrength, parent), problems, paints);
        }

        public void Dispose()
        {
            problems.Dispose();
            paints.Dispose();
        }

        private FloorShadow CreateShadow(Furniture furniture, float strength, Transform parent)
        {
            return new FloorShadow(furniture, strength, cube, shadowMaterial, parent);
        }

        private Renderer CreateBox(Furniture furniture, Color color, Transform parent)
        {
            var size = new Vector3(furniture.Width - Gap * 2f, FurnitureShape.HeightOf(furniture), furniture.Depth - Gap * 2f);
            var body = blocks.Create("Body", parent, new Bounds(Vector3.up * (size.y / 2f), size), color);
            blocks.Create("Front", parent, FrontBounds(size), BlockColors.FurnitureFront);
            return body;
        }

        /// <summary>上からも前からも見えるように、正面の縁を上から下まで覆う帯。</summary>
        private static Bounds FrontBounds(Vector3 body)
        {
            var size = new Vector3(body.x * FrontWidthRatio, body.y + FrontRise, FrontThickness);
            return new Bounds(new Vector3(0f, size.y / 2f, -(body.z - FrontThickness) / 2f - FrontRise), size);
        }
    }
}
