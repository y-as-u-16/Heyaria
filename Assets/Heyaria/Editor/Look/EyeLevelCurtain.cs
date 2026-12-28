using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>窓の穴の内側に、左右に束ねて下げるカーテン。壁より前に出すと、窓ぎわの家具に刺さる。</summary>
    internal static class EyeLevelCurtain
    {
        private const float Width = 0.36f;
        private const float Top = RoomMeshes.WindowTop - 0.04f;
        private const float Bottom = RoomMeshes.WindowBottom + 0.02f;
        private const float FromWallCenter = 0.3f;
        private const float FoldDepth = 0.055f;
        private const float Thickness = 0.02f;
        private const int Folds = 4;
        private const int StepsPerFold = 8;

        public static void AddTo(MeshDraft draft, WindowOpening window, float patternSize)
        {
            AddSide(draft, window, window.From, window.From + Width, patternSize);
            AddSide(draft, window, window.To - Width, window.To, patternSize);
        }

        private static void AddSide(MeshDraft draft, WindowOpening window, float from, float to, float patternSize)
        {
            var inward = -RoomPlan.OutwardOf(window.Side);
            var isRightPositive = Vector3.Dot(Vector3.Cross(Vector3.up, inward), window.At(1f, 0f) - window.At(0f, 0f)) < 0f;
            var first = draft.VertexCount;
            AddSheet(draft, Points(window, from, to, inward, 0f), patternSize, isRightPositive);
            AddSheet(draft, Points(window, from, to, inward, -Thickness), patternSize, !isRightPositive);
            draft.SmoothNormals(first);
        }

        private static List<Vector3> Points(WindowOpening window, float from, float to, Vector3 inward, float offset)
        {
            var points = new List<Vector3>();
            const int steps = Folds * StepsPerFold;
            for (var i = 0; i <= steps; i++)
            {
                var along = Mathf.Lerp(from, to, i / (float)steps);
                var fold = Mathf.Sin(2f * Mathf.PI * i / StepsPerFold) * FoldDepth;
                points.Add(window.At(along, 0f) + inward * (FromWallCenter + fold + offset));
            }

            return points;
        }

        private static void AddSheet(MeshDraft draft, IReadOnlyList<Vector3> points, float patternSize, bool isFlipped)
        {
            var length = 0f;
            var previous = -1;
            for (var i = 0; i < points.Count; i++)
            {
                if (i > 0) length += Vector3.Distance(points[i - 1], points[i]);
                var lower = draft.AddVertex(points[i] + Vector3.up * Bottom, Vector3.up, new Vector2(length, Bottom) / patternSize);
                draft.AddVertex(points[i] + Vector3.up * Top, Vector3.up, new Vector2(length, Top) / patternSize);
                if (previous >= 0 && isFlipped) draft.AddQuad(0, lower, lower + 1, previous + 1, previous);
                else if (previous >= 0) draft.AddQuad(0, previous, previous + 1, lower + 1, lower);
                previous = lower;
            }
        }
    }
}
