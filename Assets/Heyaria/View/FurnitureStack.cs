using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>
    /// 家具の底の高さと、画面からの選び方。重なった家具は、小さい方を大きい方の上に浮かせて、隠れずにつかめるようにする。
    /// </summary>
    public sealed class FurnitureStack
    {
        private readonly RoomLayout layout;
        private readonly FurnitureSolids solids;
        private readonly Dictionary<string, float> baseHeights = new Dictionary<string, float>();

        public FurnitureStack(RoomLayout layout, FurnitureSolids solids)
        {
            this.layout = layout;
            this.solids = solids;
            var lower = new List<PlacedFurniture>();
            foreach (var item in layout.Placements.OrderByDescending(item => AreaOf(item.Furniture)))
            {
                baseHeights.Add(item.Id, item.Furniture.IsFlat ? 0f : lower.Where(other => IsOver(item, other)).Select(TopOf).DefaultIfEmpty(0f).Max());
                if (!item.Furniture.IsFlat) lower.Add(item);
            }
        }

        /// <summary>家具の底の高さ。床に置いてあれば 0。</summary>
        public float BaseOf(string placementId) => baseHeights[placementId];

        /// <summary>画面のその場所に見えている家具。無ければ null を返す。</summary>
        /// <param name="ray">画面から奥へ伸びる線。</param>
        /// <param name="point">線が家具に当たった所。</param>
        public PlacedFurniture FindHit(Ray ray, out Vector3 point)
        {
            var standing = layout.Placements.Where(item => !item.Furniture.IsFlat).ToList();
            var hit = Nearest(standing, item => solids.DistanceTo(item, BaseOf(item.Id), ray))
                // いすの脚の間や植物の葉の間に触れても、つかめるようにする
                ?? Nearest(standing.Where(item => AreaOf(item.Furniture) == 1), item => solids.DistanceToBox(item, BaseOf(item.Id), ray))
                ?? Nearest(layout.Placements.Where(item => item.Furniture.IsFlat), item => solids.DistanceTo(item, 0f, ray))
                ?? UnderLegs(standing, ray);
            point = hit == null ? Vector3.zero : ray.GetPoint(hit.Value.Distance);
            return hit?.Item;
        }

        /// <summary>机の脚の間から見える床に触れたら、その机にする。</summary>
        private (PlacedFurniture Item, float Distance)? UnderLegs(IEnumerable<PlacedFurniture> standing, Ray ray)
        {
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var distance)) return null;

            var cell = BoardSpace.ToCell(ray.GetPoint(distance));
            return Nearest(standing.Where(item => item.Footprint.Contains(cell)), item => solids.DistanceToBox(item, BaseOf(item.Id), ray));
        }

        private static (PlacedFurniture Item, float Distance)? Nearest(IEnumerable<PlacedFurniture> items, System.Func<PlacedFurniture, float?> distanceTo)
        {
            (PlacedFurniture, float)? nearest = null;
            var nearestDistance = float.PositiveInfinity;
            foreach (var item in items)
            {
                var distance = distanceTo(item);
                if (distance == null || distance >= nearestDistance) continue;

                nearestDistance = distance.Value;
                nearest = (item, nearestDistance);
            }

            return nearest;
        }

        private float TopOf(PlacedFurniture item) => BaseOf(item.Id) + solids.HeightOf(item.Furniture);

        private static int AreaOf(Furniture furniture) => furniture.Width * furniture.Depth;

        private static bool IsOver(PlacedFurniture one, PlacedFurniture other) => one.Footprint.Cells().Any(other.Footprint.Contains);
    }
}
