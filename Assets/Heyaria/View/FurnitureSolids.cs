using System.Collections.Generic;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>
    /// 家具の立体の形。画面に出している見た目のとおりに、高さと、線が当たる所を調べる。見た目の無い家具は箱とみなす。
    /// </summary>
    public sealed class FurnitureSolids
    {
        /// <summary>どの家具も箱とみなす。</summary>
        public static readonly FurnitureSolids Boxes = new FurnitureSolids(null);

        private readonly FurnitureModelCatalog models;
        private readonly Dictionary<Furniture, Solid> solids = new Dictionary<Furniture, Solid>();

        /// <param name="models">家具の見た目。無ければ null。</param>
        public FurnitureSolids(FurnitureModelCatalog models) => this.models = models;

        /// <summary>家具の底から上までの高さ。</summary>
        public float HeightOf(Furniture furniture) => SolidOf(furniture).Bounds.max.y;

        /// <summary>線が家具に当たる所までの距離。当たらなければ null。</summary>
        /// <param name="item">置いた家具。</param>
        /// <param name="baseHeight">家具の底の高さ。</param>
        /// <param name="ray">部屋の中の線。</param>
        public float? DistanceTo(PlacedFurniture item, float baseHeight, Ray ray)
        {
            var solid = SolidOf(item.Furniture);
            var local = ToLocal(item, baseHeight, ray);
            if (!solid.Bounds.IntersectRay(local, out var toBounds)) return null;

            return solid.Triangles == null ? toBounds : DistanceTo(solid, local);
        }

        /// <summary>家具を囲む箱に、線が当たるまでの距離。当たらなければ null。</summary>
        /// <inheritdoc cref="DistanceTo(PlacedFurniture, float, Ray)"/>
        public float? DistanceToBox(PlacedFurniture item, float baseHeight, Ray ray)
        {
            var box = BoardSpace.BoundsOf(item.Footprint, HeightOf(item.Furniture));
            box.center += Vector3.up * baseHeight;
            return box.IntersectRay(ray, out var distance) ? distance : (float?)null;
        }

        private static Ray ToLocal(PlacedFurniture item, float baseHeight, Ray ray)
        {
            var toLocal = Quaternion.Inverse(BoardSpace.ToWorld(item.Rotation));
            return new Ray(toLocal * (ray.origin - BoardSpace.CenterOf(item.Footprint) - Vector3.up * baseHeight), toLocal * ray.direction);
        }

        private static float? DistanceTo(Solid solid, Ray ray)
        {
            var nearest = float.PositiveInfinity;
            for (var i = 0; i < solid.Triangles.Length; i += 3)
            {
                var distance = DistanceTo(solid.Vertices[solid.Triangles[i]], solid.Vertices[solid.Triangles[i + 1]], solid.Vertices[solid.Triangles[i + 2]], ray);
                if (distance < nearest) nearest = distance;
            }

            return float.IsPositiveInfinity(nearest) ? (float?)null : nearest;
        }

        /// <summary>三角形の裏表を問わず、線が当たるまでの距離（Möller–Trumbore 法）。当たらなければ無限大。</summary>
        private static float DistanceTo(Vector3 a, Vector3 b, Vector3 c, Ray ray)
        {
            const float parallel = 1e-9f;
            var ab = b - a;
            var ac = c - a;
            var side = Vector3.Cross(ray.direction, ac);
            var slant = Vector3.Dot(ab, side);
            if (Mathf.Abs(slant) < parallel) return float.PositiveInfinity;

            var toOrigin = ray.origin - a;
            var u = Vector3.Dot(toOrigin, side) / slant;
            if (u < 0f || u > 1f) return float.PositiveInfinity;

            var turn = Vector3.Cross(toOrigin, ab);
            var v = Vector3.Dot(ray.direction, turn) / slant;
            if (v < 0f || u + v > 1f) return float.PositiveInfinity;

            var distance = Vector3.Dot(ac, turn) / slant;
            return distance > 0f ? distance : float.PositiveInfinity;
        }

        private Solid SolidOf(Furniture furniture)
        {
            if (solids.TryGetValue(furniture, out var solid)) return solid;

            solid = Create(furniture);
            solids.Add(furniture, solid);
            return solid;
        }

        private Solid Create(Furniture furniture)
        {
            var model = models == null ? null : models.Find(furniture.Id);
            if (model != null) return new Solid(model.Mesh);

            var size = new Vector3(furniture.Width, FurnitureShape.HeightOf(furniture), furniture.Depth);
            return new Solid(new Bounds(Vector3.up * (size.y / 2f), size));
        }

        private sealed class Solid
        {
            public Solid(Bounds bounds) => Bounds = bounds;

            public Solid(Mesh mesh)
            {
                Bounds = mesh.bounds;
                // 読むたびに写しが作られるので、1 回だけ読む
                Vertices = mesh.vertices;
                Triangles = mesh.triangles;
            }

            public Bounds Bounds { get; }

            public Vector3[] Vertices { get; }

            /// <summary>箱なら null。</summary>
            public int[] Triangles { get; }
        }
    }
}
