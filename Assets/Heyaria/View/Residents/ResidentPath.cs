using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>部屋を歩く道。歩いた長さから、そのときの場所と向きを求める。</summary>
    internal sealed class ResidentPath
    {
        // 曲がり角で急に向きが変わらないように、前後のこの長さをならして向きを決める
        private const float TurnCells = 0.5f;

        private readonly IReadOnlyList<Vector2> points;

        /// <param name="route">1 マスずつの道順。</param>
        /// <param name="canPass">体が触れてもよいマスか。</param>
        public ResidentPath(IReadOnlyList<GridPoint> route, Func<GridPoint, bool> canPass)
        {
            var centers = route.Select(StrollPath.CenterOf).ToList();
            points = StrollPath.Straighten(centers[0], centers.Skip(1).ToList(), canPass, StrollPath.BodyClearance).Prepend(centers[0]).ToList();
            Length = points.Zip(points.Skip(1), Vector2.Distance).Sum();
        }

        /// <summary>歩く長さ。単位はマス。</summary>
        public float Length { get; }

        /// <returns>間取りの点。</returns>
        public Vector2 At(float distance)
        {
            for (var i = 1; i < points.Count; i++)
            {
                var step = Vector2.Distance(points[i - 1], points[i]);
                if (distance <= step) return Vector2.Lerp(points[i - 1], points[i], distance / step);
                distance -= step;
            }

            return points[points.Count - 1];
        }

        /// <returns>進む向き。長さは 1 とは限らない。</returns>
        public Vector2 HeadingAt(float distance) => At(Mathf.Min(distance + TurnCells, Length)) - At(Mathf.Max(distance - TurnCells, 0f));
    }
}
