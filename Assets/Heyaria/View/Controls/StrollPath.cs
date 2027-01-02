using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>マスごとの道順を、壁と家具から離れたまま、なるべくまっすぐな線にする。何度も曲がると酔いやすい。</summary>
    internal static class StrollPath
    {
        /// <summary>壁や家具から空ける長さ。マスの中央を通れば必ず空くように、0.5 より小さくする。</summary>
        public const float Clearance = 0.3f;

        /// <summary>見えている人の体が、壁や家具に触れない長さ。</summary>
        public const float BodyClearance = 0.45f;

        // ちょうど空ける長さだけ離れた所は、通れるとみなす
        private const float Tolerance = 0.001f;

        public static Vector2 CenterOf(GridPoint cell) => new Vector2(cell.X + 0.5f, cell.Y + 0.5f);

        /// <summary>今いる場所から行き先までに、順に通る点。今いる場所は含めない。</summary>
        public static IReadOnlyList<Vector2> Find(Strolling strolling, Vector2 from, Vector2 to)
        {
            var points = strolling.FindRoute(CellAt(from), to.x, to.y).Select(CenterOf).ToList();
            // 今いるマスのまま行き先も同じなら、マスの中央へ寄り直さない
            return points.Count <= 1 ? new List<Vector2>() : Straighten(from, points, strolling.CanStandAt, Clearance);
        }

        /// <summary>1 マスずつの点を、まっすぐ行ける所までつなぎ直す。</summary>
        /// <param name="from">今いる場所。</param>
        /// <param name="points">順に通る点。</param>
        /// <param name="canPass">通れるマスか。</param>
        /// <param name="clearance">通れないマスから空ける長さ。0.5 より小さくする。</param>
        public static IReadOnlyList<Vector2> Straighten(Vector2 from, IReadOnlyList<Vector2> points, Func<GridPoint, bool> canPass, float clearance)
        {
            var path = new List<Vector2>();
            var current = from;
            for (var next = 0; next < points.Count; next++)
            {
                while (next + 1 < points.Count && IsClear(canPass, current, points[next + 1], clearance)) next++;
                current = points[next];
                path.Add(current);
            }

            return path;
        }

        /// <summary>2 点をまっすぐ結ぶ線が、壁と家具から離れているか。</summary>
        public static bool IsClear(Strolling strolling, Vector2 from, Vector2 to) => IsClear(strolling.CanStandAt, from, to, Clearance);

        private static bool IsClear(Func<GridPoint, bool> canPass, Vector2 from, Vector2 to, float clearance)
        {
            var min = CellAt(Vector2.Min(from, to) - Vector2.one * clearance);
            var max = CellAt(Vector2.Max(from, to) + Vector2.one * clearance);
            var line = new CellLine(from.x, from.y, to.x, to.y);
            for (var y = min.Y; y <= max.Y; y++)
            {
                for (var x = min.X; x <= max.X; x++)
                {
                    if (!canPass(new GridPoint(x, y)) && line.Crosses(new GridPoint(x, y), clearance - Tolerance)) return false;
                }
            }

            return true;
        }

        private static GridPoint CellAt(Vector2 spot) => new GridPoint(Mathf.FloorToInt(spot.x), Mathf.FloorToInt(spot.y));
    }
}
