using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>家具の足元のやわらかい影。選んでいる間は、光る縁取りに変わる。</summary>
    internal sealed class FloorShadow
    {
        // 床の印（梁の下は高さ 0.02）と重なると、面がちらつく
        private const float FlatHeight = 0.03f;

        // ラグ（FurnitureShape の高さ 0.06）より低いと、ラグの上の家具の影が隠れる
        private const float NormalHeight = 0.07f;
        private const float Margin = 0.35f;
        private const float Thickness = 0.001f;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Color GlowColor = new Color(1f, 0.74f, 0.2f, 1f);

        private readonly Transform board;
        private readonly Renderer renderer;
        private readonly Color shadowColor;
        private readonly float height;

        public FloorShadow(Furniture furniture, float strength, Mesh cube, Material material, Transform parent)
        {
            board = new GameObject("Shadow", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            board.SetParent(parent, false);
            board.localScale = new Vector3(furniture.Width + Margin * 2f, Thickness, furniture.Depth + Margin * 2f);
            board.GetComponent<MeshFilter>().sharedMesh = cube;
            renderer = board.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            height = furniture.IsFlat ? FlatHeight : NormalHeight;
            var color = material.GetColor(ColorId);
            shadowColor = new Color(color.r, color.g, color.b, color.a * strength);
            Glow(false);
            KeepOnFloor(0f);
        }

        public void Glow(bool isGlowing)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor(ColorId, isGlowing ? GlowColor : shadowColor);
            renderer.SetPropertyBlock(properties);
        }

        public void KeepOnFloor(float bodyHeight) => board.localPosition = Vector3.up * (height - bodyHeight);
    }
}
