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
        private const float ShadowMargin = 0.35f;
        private const float ShadowThickness = 0.001f;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly FurnitureModelCatalog models;
        private readonly BlockFactory blocks;
        private readonly Mesh cube;
        private readonly Material shadowMaterial;
        private readonly ProblemMaterials problems = new ProblemMaterials();

        public FurnitureBuilder(FurnitureModelCatalog models, BlockFactory blocks, Mesh cube, Material shadowMaterial)
        {
            this.models = models;
            this.blocks = blocks;
            this.cube = cube;
            this.shadowMaterial = shadowMaterial;
        }

        /// <param name="furniture">家具の種類。</param>
        /// <param name="boxColor">見た目の無い家具を箱で描くときの色。</param>
        /// <param name="parent">家具の足元。</param>
        public FurnitureBody Build(Furniture furniture, Color boxColor, Transform parent)
        {
            var model = models == null ? null : models.Find(furniture.Id);
            if (model == null) return new FurnitureBody(CreateBox(furniture, boxColor, parent), CreateShadow(furniture, 1f, parent), problems);

            var body = Object.Instantiate(model, parent, false);
            return new FurnitureBody(body.Body, CreateShadow(furniture, model.ShadowStrength, parent), problems);
        }

        public void Dispose() => problems.Dispose();

        private Renderer CreateBox(Furniture furniture, Color color, Transform parent)
        {
            var size = new Vector3(furniture.Width - Gap * 2f, FurnitureShape.HeightOf(furniture), furniture.Depth - Gap * 2f);
            var body = blocks.Create("Body", parent, new Bounds(Vector3.up * (size.y / 2f), size), color);
            blocks.Create("Front", parent, FrontBounds(size), BlockColors.FurnitureFront);
            return body;
        }

        private Transform CreateShadow(Furniture furniture, float strength, Transform parent)
        {
            var shadow = new GameObject("Shadow", typeof(MeshFilter), typeof(MeshRenderer));
            shadow.transform.SetParent(parent, false);
            shadow.transform.localScale = new Vector3(furniture.Width + ShadowMargin * 2f, ShadowThickness, furniture.Depth + ShadowMargin * 2f);
            shadow.GetComponent<MeshFilter>().sharedMesh = cube;
            var renderer = shadow.GetComponent<Renderer>();
            renderer.sharedMaterial = shadowMaterial;
            var color = shadowMaterial.GetColor(ColorId);
            var properties = new MaterialPropertyBlock();
            properties.SetColor(ColorId, new Color(color.r, color.g, color.b, color.a * strength));
            renderer.SetPropertyBlock(properties);
            return shadow.transform;
        }

        /// <summary>上からも前からも見えるように、正面の縁を上から下まで覆う帯。</summary>
        private static Bounds FrontBounds(Vector3 body)
        {
            var size = new Vector3(body.x * FrontWidthRatio, body.y + FrontRise, FrontThickness);
            return new Bounds(new Vector3(0f, size.y / 2f, -(body.z - FrontThickness) / 2f - FrontRise), size);
        }
    }
}
