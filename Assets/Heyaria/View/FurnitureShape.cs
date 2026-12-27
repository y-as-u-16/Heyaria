using System.Collections.Generic;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>家具のおおよその形と、画面からの選び方。</summary>
    public static class FurnitureShape
    {
        private const float TallHeight = 2.8f;
        private const float NormalHeight = 1.5f;
        private const float WalkableHeight = 0.35f;
        private const float FlatHeight = 0.08f;

        public static float HeightOf(Furniture furniture)
        {
            if (furniture.IsFlat) return FlatHeight;
            if (furniture.IsWalkable) return WalkableHeight;
            return furniture.IsTall ? TallHeight : NormalHeight;
        }

        /// <summary>線が最初に当たる家具。無ければ null を返す。</summary>
        public static PlacedFurniture FindHit(IEnumerable<PlacedFurniture> placements, Ray ray, out Vector3 point)
        {
            PlacedFurniture nearest = null;
            var nearestDistance = float.PositiveInfinity;
            foreach (var item in placements)
            {
                var bounds = BoardSpace.BoundsOf(item.Footprint, HeightOf(item.Furniture));
                if (!bounds.IntersectRay(ray, out var distance) || distance >= nearestDistance) continue;

                nearest = item;
                nearestDistance = distance;
            }

            point = nearest == null ? Vector3.zero : ray.GetPoint(nearestDistance);
            return nearest;
        }
    }
}
