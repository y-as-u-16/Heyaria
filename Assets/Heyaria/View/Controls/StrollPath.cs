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

        // ちょうど Clearance だけ離れた所は、通れるとみなす
        private const float Reach = Clearance - 0.001f;

        public static Vector2 CenterOf(GridPoint cell) => new Vector2(cell.X + 0.5f, cell.Y + 0.5f);

        /// <summary>今いる場所から行き先までに、順に通る点。今いる場所は含めない。</summary>
        public static IReadOnlyList<Vector2> Find(Strolling strolling, Vector2 from, Vector2 to)
        {
            var points = strolling.FindRoute(CellAt(from), to.x, to.y).Select(CenterOf).ToList();
            // 今いるマスのまま行き先も同じなら、マスの中央へ寄り直さない
            if (points.Count <= 1) return new List<Vector2>();

            var path = new List<Vector2>();
            var current = from;
            for (var next = 0; next < points.Count; next++)
            {
                while (next + 1 < points.Count && IsClear(strolling, current, points[next + 1])) next++;
                current = points[next];
                path.Add(current);
            }

            return path;
        }

        /// <summary>2 点をまっすぐ結ぶ線が、壁と家具から離れているか。</summary>
        public static bool IsClear(Strolling strolling, Vector2 from, Vector2 to)
        {
            var min = CellAt(Vector2.Min(from, to) - Vector2.one * Clearance);
            var max = CellAt(Vector2.Max(from, to) + Vector2.one * Clearance);
            var line = new CellLine(from.x, from.y, to.x, to.y);
            for (var y = min.Y; y <= max.Y; y++)
            {
                for (var x = min.X; x <= max.X; x++)
                {
                    if (!strolling.CanStandAt(new GridPoint(x, y)) && line.Crosses(new GridPoint(x, y), Reach)) return false;
                }
            }

            return true;
        }

        private static GridPoint CellAt(Vector2 spot) => new GridPoint(Mathf.FloorToInt(spot.x), Mathf.FloorToInt(spot.y));
    }
}
