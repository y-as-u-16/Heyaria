using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>
    /// 家具 1 つの形とマテリアル。単位はマス（約 40 cm）で、原点は床の中央、正面は Z の負の向き。
    /// 大きさは furniture.json のマス数から隣との隙間を引いたもの、高さは FurnitureShape に合わせる。
    /// </summary>
    internal sealed class FurnitureRecipe
    {
        private readonly MeshDraft draft = new MeshDraft();

        public FurnitureRecipe(string furnitureId, float shadowStrength, params LookMaterial[] materials)
        {
            FurnitureId = furnitureId;
            ShadowStrength = shadowStrength;
            Materials = materials;
        }

        public string FurnitureId { get; }

        public float ShadowStrength { get; }

        /// <summary>先頭が、色替えで変える部分。</summary>
        public IReadOnlyList<LookMaterial> Materials { get; }

        public Mesh ToMesh() => draft.ToMesh(FurnitureId);

        public void Legs(int slot, float width, float depth, float height, float thickness)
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

        public void Lathe(int slot, params (float Radius, float Height)[] profile)
        {
            LatheShape.AddTo(draft, slot, Materials[slot].Pattern.Size, profile.Select(point => new Vector2(point.Radius, point.Height)).ToList());
        }

        public void Leaf(int slot, float direction, float reach, float rise, float width)
        {
            new LeafShape(Vector3.up * 0.4f, direction, reach, rise, width).AddTo(draft, slot, Materials[slot].Pattern.Size);
        }

        public void Box(int slot, Vector3 center, Vector3 size, float radius, float puff = 0f, float tilt = 0f)
        {
            new RoundedBox(center, size, radius, puff, tilt).AddTo(draft, slot, Materials[slot].Pattern.Size);
        }
    }
}
