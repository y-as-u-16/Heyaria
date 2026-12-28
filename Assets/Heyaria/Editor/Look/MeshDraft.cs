using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heyaria.Editor
{
    /// <summary>マテリアルの番号ごとに面をためて、1 つのメッシュにする。</summary>
    internal sealed class MeshDraft
    {
        private readonly List<Vector3> positions = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly SortedDictionary<int, List<int>> triangles = new SortedDictionary<int, List<int>>();

        public bool IsEmpty => positions.Count == 0;

        public int VertexCount => positions.Count;

        public int AddVertex(Vector3 position, Vector3 normal, Vector2 uv)
        {
            positions.Add(position);
            normals.Add(normal);
            uvs.Add(uv);
            return positions.Count - 1;
        }

        /// <summary>頂点は、表から見て時計回りに渡す。</summary>
        public void AddQuad(int slot, int a, int b, int c, int d) => AddTriangles(slot, new[] { a, b, c, a, c, d });

        /// <summary>頂点は、表から見て時計回りに 3 つずつ渡す。</summary>
        public void AddTriangles(int slot, IEnumerable<int> corners)
        {
            if (!triangles.TryGetValue(slot, out var list)) triangles.Add(slot, list = new List<int>());
            list.AddRange(corners);
        }

        /// <summary>軸に沿った平らな四角。模様は壁や床で途切れないように、部屋全体の座標に合わせる。</summary>
        public void AddFlatQuad(int slot, Vector3 corner, Vector3 right, Vector3 up, float patternSize, Vector2 patternOffset = default)
        {
            var normal = Vector3.Cross(up, right).normalized;
            int Corner(Vector3 position)
            {
                var uv = Mathf.Abs(normal.y) > 0.5f ? new Vector2(position.x, position.z) : new Vector2(position.x + position.z, position.y);
                return AddVertex(position, normal, uv / patternSize + patternOffset);
            }

            AddQuad(slot, Corner(corner), Corner(corner + up), Corner(corner + up + right), Corner(corner + right));
        }

        /// <summary>角の丸みが見えない細い部品に使う、面の少ない箱。</summary>
        public void AddFlatBox(Vector3 center, Vector3 size, float patternSize, int slot = 0, Vector2 patternOffset = default)
        {
            var min = center - size / 2f;
            var max = center + size / 2f;
            var across = Vector3.right * size.x;
            var up = Vector3.up * size.y;
            var deep = Vector3.forward * size.z;
            AddFlatQuad(slot, min + deep, -deep, up, patternSize, patternOffset);
            AddFlatQuad(slot, min + across, deep, up, patternSize, patternOffset);
            AddFlatQuad(slot, min, across, up, patternSize, patternOffset);
            AddFlatQuad(slot, max - up, -across, up, patternSize, patternOffset);
            AddFlatQuad(slot, min + up, across, deep, patternSize, patternOffset);
            AddFlatQuad(slot, min + deep, across, -deep, patternSize, patternOffset);
        }

        public void SmoothNormals(int firstVertex)
        {
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 10000f);
            var sums = new Dictionary<Vector3Int, Vector3>();
            foreach (var list in triangles.Values)
            {
                for (var i = 0; i < list.Count; i += 3)
                {
                    if (list[i] < firstVertex) continue;

                    var face = Vector3.Cross(positions[list[i + 1]] - positions[list[i]], positions[list[i + 2]] - positions[list[i]]);
                    for (var corner = 0; corner < 3; corner++)
                    {
                        var key = Key(positions[list[i + corner]]);
                        sums[key] = sums.TryGetValue(key, out var sum) ? sum + face : face;
                    }
                }
            }

            for (var i = firstVertex; i < positions.Count; i++) normals[i] = sums[Key(positions[i])].normalized;
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = triangles.Count;
            foreach (var (list, index) in triangles.Values.Select((list, index) => (list, index))) mesh.SetTriangles(list, index);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
