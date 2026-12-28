using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>窓の外に見える、ベランダの手すりと景色の絵。</summary>
    internal static class EyeLevelOutside
    {
        public const string Picture = "outside_garden";

        private const float PictureDistance = 7f;
        private const float PictureWidth = 20f;
        private const float PictureMargin = 6f;
        // 絵の上端と下端は、繰り返しで反対の端の色がにじむので使わない
        private const float PictureEdge = 0.01f;
        private const float PictureBottom = -3.5f;
        private const float PictureTop = 6.5f;
        private const float RailDistance = 1.9f;
        private const float RailTop = 1.25f;
        private const float RailThickness = 0.07f;
        private const float BarThickness = 0.03f;
        private const float BarGap = 0.26f;
        private const float RailMargin = 1.4f;

        /// <summary>窓から斜めに見ても絵が途切れないように、同じ壁の窓をまとめて、左右・正面・上下を囲む。</summary>
        public static void AddPictureTo(MeshDraft draft, IReadOnlyCollection<WindowOpening> windowsOnWall)
        {
            var window = windowsOnWall.First();
            var outward = RoomPlan.OutwardOf(window.Side);
            var isRightPositive = Vector3.Dot(Vector3.Cross(Vector3.up, outward), window.At(1f, 0f) - window.At(0f, 0f)) > 0f;
            var (left, right) = (windowsOnWall.Min(each => each.From) - PictureMargin, windowsOnWall.Max(each => each.To) + PictureMargin);
            if (!isRightPositive) (left, right) = (right, left);
            var toRight = Mathf.Sign(right - left);
            int Corner(float along, float height, float distance, float pictureAlong, Vector3 normal)
            {
                var uv = new Vector2(pictureAlong / PictureWidth, Mathf.Lerp(PictureEdge, 1f - PictureEdge, Mathf.InverseLerp(PictureBottom, PictureTop, height)));
                return draft.AddVertex(window.At(along, height) + outward * distance, normal, uv);
            }

            var outline = new[]
            {
                (along: left, distance: 0f, picture: left - toRight * PictureDistance),
                (along: left, distance: PictureDistance, picture: left),
                (along: right, distance: PictureDistance, picture: right),
                (along: right, distance: 0f, picture: right + toRight * PictureDistance),
            };
            for (var i = 1; i < outline.Length; i++)
            {
                var (from, to) = (outline[i - 1], outline[i]);
                int Side((float along, float distance, float picture) point, float height) => Corner(point.along, height, point.distance, point.picture, -outward);
                draft.AddQuad(0, Side(from, PictureBottom), Side(from, PictureTop), Side(to, PictureTop), Side(to, PictureBottom));
            }

            int Flat(float along, float distance, float height, Vector3 normal) => Corner(along, height, distance, along, normal);
            draft.AddQuad(0,
                Flat(left, 0f, PictureBottom, Vector3.up), Flat(left, PictureDistance, PictureBottom, Vector3.up),
                Flat(right, PictureDistance, PictureBottom, Vector3.up), Flat(right, 0f, PictureBottom, Vector3.up));
            draft.AddQuad(0,
                Flat(left, PictureDistance, PictureTop, Vector3.down), Flat(left, 0f, PictureTop, Vector3.down),
                Flat(right, 0f, PictureTop, Vector3.down), Flat(right, PictureDistance, PictureTop, Vector3.down));
        }

        public static void AddRailTo(MeshDraft draft, WindowOpening window)
        {
            var outward = RoomPlan.OutwardOf(window.Side) * RailDistance;
            var (from, to) = (window.From - RailMargin, window.To + RailMargin);
            Vector3 Size(float along, float height, float deep) => window.IsAlongX ? new Vector3(along, height, deep) : new Vector3(deep, height, along);
            foreach (var height in new[] { 0.12f, RailTop })
            {
                draft.AddFlatBox(window.At(window.Middle, height) + outward, Size(to - from, RailThickness, RailThickness), 1f);
            }

            for (var along = from; along <= to; along += BarGap)
            {
                draft.AddFlatBox(window.At(along, (0.12f + RailTop) / 2f) + outward, Size(BarThickness, RailTop - 0.12f, BarThickness), 1f);
            }
        }
    }
}
