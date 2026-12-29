using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>窓の穴の内側に、左右に束ねて下げるカーテン。壁より前に出すと、窓ぎわの家具に刺さる。</summary>
    internal static class EyeLevelCurtain
    {
        private const float Width = 0.42f;
        private const float HemSpread = 0.05f;
        private const float Top = RoomMeshes.WindowTop - 0.04f;
        private const float Bottom = RoomMeshes.WindowBottom + 0.03f;
        private const float FromWallCenter = 0.3f;
        private const float FoldDepth = 0.065f;
        private const float Thickness = 0.02f;
        private const float HemWave = 0.018f;
        private const int Folds = 3;
        private const int StepsPerFold = 8;
        private const int Steps = Folds * StepsPerFold;

        // 大きくするほど、ひだの先がふくらんで丸くなる。大きすぎると布が重なる
        private const float Roundness = 0.4f;

        // 上から下へ。ひだの形が変わる上端と裾を細かくする
        private static readonly float[] Heights = { 1f, 0.93f, 0.68f, 0.4f, 0.14f, 0f };

        public static void AddTo(MeshDraft draft, WindowOpening window, float patternSize)
        {
            AddSide(draft, window, window.From, 1f, patternSize);
            AddSide(draft, window, window.To, -1f, patternSize);
        }

        /// <param name="draft">足す先。</param>
        /// <param name="window">窓。</param>
        /// <param name="edge">窓枠に付く側の端。</param>
        /// <param name="direction">窓の中央へ向かう向き。</param>
        /// <param name="patternSize">模様の画像 1 枚分の長さ。</param>
        private static void AddSide(MeshDraft draft, WindowOpening window, float edge, float direction, float patternSize)
        {
            var inward = -RoomPlan.OutwardOf(window.Side);
            var isRightPositive = Vector3.Dot(Vector3.Cross(Vector3.up, inward), window.At(1f, 0f) - window.At(0f, 0f)) < 0f;
            var isFlipped = isRightPositive != direction > 0f;
            // 左右と窓ごとに、違う形のひだにする
            var seed = edge * 1.7f + window.Line * 0.9f;

            Vector3 PointAt(int step, float height, float offset)
            {
                var (along, depth, rise) = FoldAt((float)step / Steps, height, seed);
                var y = Mathf.Lerp(Bottom, Top, height) + rise;
                return window.At(edge + direction * along, 0f) + inward * (FromWallCenter + depth + offset) + Vector3.up * y;
            }

            var first = draft.VertexCount;
            var front = Heights.Select(height => Enumerable.Range(0, Steps + 1).Select(step => PointAt(step, height, 0f))
                .Append(PointAt(Steps, height, -Thickness)).ToList()).ToList();
            front.Add(Enumerable.Range(0, Steps + 1).Append(Steps).Select(step => PointAt(step, 0f, -Thickness)).ToList());
            AddSheet(draft, front, patternSize, isFlipped);
            // 裏も表と同じ細かさにしないと、丸い所で表へ突き抜ける
            var back = Heights.Select(height => Enumerable.Range(0, Steps + 1).Select(step => PointAt(step, height, -Thickness)).ToList()).ToList();
            AddSheet(draft, back, patternSize, !isFlipped);
            draft.SmoothNormals(first);
        }

        /// <summary>布の上の点の、窓枠からの距離・部屋側への出方・裾の上がり方。</summary>
        /// <param name="across">窓枠の側を 0、窓の中央の側を 1 とした位置。</param>
        /// <param name="height">裾を 0、上端を 1 とした高さ。</param>
        /// <param name="seed">ひだの形を変える値。</param>
        private static (float Along, float Depth, float Rise) FoldAt(float across, float height, float seed)
        {
            var low = 1f - height;
            // ひだの幅をそろえず、下へ行くほど少しずつ横へ流す
            var phase = 2f * Mathf.PI * Folds * across + 0.75f * Mathf.Sin(2f * Mathf.PI * across + seed) + 0.45f * low * Mathf.Sin(3f * across + seed * 2f);
            var pinch = Mathf.Lerp(1f, 0.6f, Mathf.InverseLerp(0.9f, 1f, height));
            var depth = FoldDepth * pinch * (0.8f + 0.2f * Mathf.Sin(5f * across + seed * 3f));
            var sway = 0.012f * low * Mathf.Sin(4f * across + seed);
            var width = Width + HemSpread * low * low;
            var bulge = -Roundness * width / (2f * Mathf.PI * Folds) * Mathf.Sin(2f * phase);
            var along = Mathf.Clamp(width * across + bulge, 0f, width);
            return (along, depth * Mathf.Sin(phase) + sway, HemWave * low * low * low * (1f + Mathf.Sin(phase + seed)) / 2f);
        }

        private static void AddSheet(MeshDraft draft, IReadOnlyList<List<Vector3>> rows, float patternSize, bool isFlipped)
        {
            var columns = rows[0].Count;
            var first = draft.VertexCount;
            foreach (var row in rows)
            {
                var length = 0f;
                for (var i = 0; i < columns; i++)
                {
                    // 模様の横の位置を上端の長さでそろえると、織り目が斜めに流れない
                    if (i > 0) length += Vector3.Distance(rows[0][i - 1], rows[0][i]);
                    draft.AddVertex(row[i], Vector3.up, new Vector2(length, row[i].y) / patternSize);
                }
            }

            for (var j = 0; j < rows.Count - 1; j++)
            {
                for (var i = 0; i < columns - 1; i++)
                {
                    var upper = first + j * columns + i;
                    var lower = upper + columns;
                    if (isFlipped) draft.AddQuad(0, lower + 1, upper + 1, upper, lower);
                    else draft.AddQuad(0, lower, upper, upper + 1, lower + 1);
                }
            }
        }
    }
}
