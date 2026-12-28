using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>既製の家具の形。床に立て、決めた大きさにぴったり合わせる。</summary>
    internal readonly struct ReadyMadeShape
    {
        // 既製の形は正面が Z の正の向きなので、半回転させる
        private static readonly Quaternion Turn = Quaternion.Euler(0f, 180f, 0f);

        private readonly IReadOnlyList<Mesh> parts;
        private readonly Vector3 foot;
        private readonly Vector3 scale;

        /// <param name="parts">形の部分。並び順がマテリアルの番号になる。</param>
        /// <param name="size">仕上がりの幅・高さ・奥行き。</param>
        public ReadyMadeShape(IReadOnlyList<Mesh> parts, Vector3 size)
        {
            this.parts = parts;
            var bounds = parts[0].bounds;
            foreach (var part in parts.Skip(1)) bounds.Encapsulate(part.bounds);
            foot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            scale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
        }

        public void AddTo(MeshDraft draft)
        {
            for (var slot = 0; slot < parts.Count; slot++) AddPart(draft, slot, parts[slot]);
        }

        private void AddPart(MeshDraft draft, int slot, Mesh part)
        {
            var (vertices, normals, uvs) = (part.vertices, part.normals, part.uv);
            var indexes = new int[vertices.Length];
            for (var i = 0; i < vertices.Length; i++)
            {
                // 縦横の縮め方が違うので、面の向きは逆の割合で直す
                var normal = new Vector3(normals[i].x / scale.x, normals[i].y / scale.y, normals[i].z / scale.z).normalized;
                indexes[i] = draft.AddVertex(Turn * Vector3.Scale(vertices[i] - foot, scale), Turn * normal, uvs[i]);
            }

            draft.AddTriangles(slot, part.triangles.Select(corner => indexes[corner]));
        }
    }
}
