using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>壁のメッシュ。切り口は光を焼き込まずに単色で描くので、側面と分ける。</summary>
    internal readonly struct WallMeshes
    {
        public WallMeshes(MeshDraft sides, MeshDraft caps)
        {
            Sides = sides;
            Caps = caps;
        }

        public MeshDraft Sides { get; }

        public MeshDraft Caps { get; }
    }

    /// <summary>間取りから、床と壁のメッシュを作る。</summary>
    internal sealed class RoomMeshes
    {
        public const float LowWallHeight = 0.6f;
        public const float WallHeight = 3.4f;
        public const float WindowBottom = 0.06f;
        public const float WindowTop = 2.8f;
        private const float FloorThickness = 0.3f;
        private const float SkyBlockerHeight = 18f;
        private const int MinTallWallCells = 4;

        private readonly RoomPlan plan;
        private readonly float[] xs;
        private readonly float[] ys;

        public RoomMeshes(RoomPlan plan)
        {
            this.plan = plan;
            xs = CutsAlong(plan.Map.Width, side => side == WallSide.North || side == WallSide.South);
            ys = CutsAlong(plan.Map.Depth, side => side == WallSide.West || side == WallSide.East);
        }

        /// <summary>床の表面。光の画像で途切れないように、部屋全体で 1 枚に広げる。</summary>
        public Mesh Floor()
        {
            var draft = new MeshDraft();
            var blocks = MapBlocksOf(CellKind.Floor, CellKind.Beam).ToList();
            foreach (var cells in blocks)
            {
                var corner = new Vector3(cells.TopLeft.X, 0f, -(cells.TopLeft.Y + cells.Depth));
                draft.AddFlatQuad(0, corner, Vector3.right * cells.Width, Vector3.forward * cells.Depth, LookPattern.Floor.Size);
            }

            var mesh = draft.ToMesh("Floor");
            var size = Mathf.Max(plan.Map.Width, plan.Map.Depth);
            mesh.SetUVs(1, mesh.vertices.Select(vertex => new Vector2(vertex.x, plan.Map.Depth + vertex.z) / size).ToList());
            return mesh;
        }

        /// <summary>いつも見えている低い壁と、床の切り口。</summary>
        public WallMeshes LowWalls()
        {
            return Build(new[] { -FloorThickness, 0f, WindowBottom, LowWallHeight }, (x, y, height) =>
            {
                var kind = plan.KindAt(x, y);
                if (height < 0f) return kind != CellKind.Outside;
                return kind == CellKind.Wall && !IsWindow(x, y, height);
            });
        }

        /// <summary>部屋の奥になったときだけ見せる、外側の壁の上の部分。</summary>
        public WallMeshes TallWalls(WallSide side)
        {
            return Build(new[] { LowWallHeight, WindowTop, WallHeight }, (x, y, height) => SideAt(x, y) == side && IsLongWall(x, y, side) && !IsWindow(x, y, height));
        }

        /// <summary>窓のある壁を、奥になったときに高くするか。</summary>
        public bool IsTall(WindowOpening window)
        {
            var line = window.Line + 0.5f;
            return window.IsAlongX ? IsLongWall(window.Middle, line, window.Side) : IsLongWall(line, window.Middle, window.Side);
        }

        /// <summary>
        /// 焼き込みのときだけ置く壁。部屋の中の壁も天井の高さまで伸ばし、日の当たる側は、日差しが窓だけから入るようにさらに高くする。
        /// </summary>
        public WallMeshes LightBlockers(IReadOnlyCollection<WallSide> sunnySides)
        {
            return Build(new[] { LowWallHeight, WallHeight, SkyBlockerHeight }, (x, y, height) =>
            {
                if (plan.KindAt(x, y) != CellKind.Wall || IsWindow(x, y, height)) return false;

                var side = SideAt(x, y);
                return height < WallHeight ? side == WallSide.None || !IsLongWall(x, y, side) : sunnySides.Contains(side);
            });
        }

        private WallMeshes Build(float[] heights, Func<float, float, float, bool> isSolid)
        {
            var sides = new MeshDraft();
            var caps = new MeshDraft();
            for (var i = 0; i < xs.Length - 1; i++)
            {
                for (var j = 0; j < ys.Length - 1; j++)
                {
                    for (var k = 0; k < heights.Length - 1; k++)
                    {
                        bool Solid(int di, int dj, int dk)
                        {
                            if (k + dk < 0 || k + dk >= heights.Length - 1) return false;
                            return isSolid(Middle(xs, i + di), Middle(ys, j + dj), Middle(heights, k + dk));
                        }

                        if (!Solid(0, 0, 0)) continue;

                        var min = new Vector3(xs[i], heights[k], -ys[j + 1]);
                        var max = new Vector3(xs[i + 1], heights[k + 1], -ys[j]);
                        var across = Vector3.right * (max.x - min.x);
                        var up = Vector3.up * (max.y - min.y);
                        var deep = Vector3.forward * (max.z - min.z);
                        void AddSide(int di, int dj, Vector3 corner, Vector3 right)
                        {
                            if (Solid(di, dj, 0)) return;

                            var draft = IsInsideWall(Middle(xs, i + di), Middle(ys, j + dj), Middle(heights, k)) ? caps : sides;
                            draft.AddFlatQuad(0, corner, right, up, LookPattern.Wall.Size);
                        }

                        AddSide(-1, 0, min + deep, -deep);
                        AddSide(1, 0, min + across, deep);
                        AddSide(0, 1, min, across);
                        AddSide(0, -1, max - up, -across);
                        if (!Solid(0, 0, 1) && !IsFloorSurface(min, max)) caps.AddFlatQuad(0, min + up, across, deep, LookPattern.Wall.Size);
                    }
                }
            }

            return new WallMeshes(sides, caps);
        }

        /// <summary>交わる壁を低くしたときにだけ見える面。中に光は届かないので、切り口として描く。</summary>
        private bool IsInsideWall(float x, float y, float height) => plan.KindAt(x, y) == CellKind.Wall && !IsWindow(x, y, height);

        private bool IsFloorSurface(Vector3 min, Vector3 max)
        {
            return max.y <= 0f && plan.KindAt((min.x + max.x) / 2f, -(min.z + max.z) / 2f) != CellKind.Wall;
        }

        private IEnumerable<CellRect> MapBlocksOf(params CellKind[] kinds)
        {
            return View.MapBlocks.Split(plan.Map).Where(block => kinds.Contains(block.Kind)).Select(block => block.Cells);
        }

        private WallSide SideAt(float x, float y) => plan.SideOf(new GridPoint(Mathf.FloorToInt(x), Mathf.FloorToInt(y)));

        /// <summary>玄関の脇のような短い壁だけを高くすると、柱に見えてしまう。</summary>
        private bool IsLongWall(float x, float y, WallSide side)
        {
            var isAlongX = side == WallSide.North || side == WallSide.South;
            int CountToward(int step)
            {
                var count = 0;
                while (count < MinTallWallCells && SideAt(x + (isAlongX ? step * (count + 1) : 0), y + (isAlongX ? 0 : step * (count + 1))) == side) count++;
                return count;
            }

            return CountToward(-1) + 1 + CountToward(1) >= MinTallWallCells;
        }

        private bool IsWindow(float x, float y, float height)
        {
            if (height < WindowBottom || height > WindowTop) return false;

            return plan.Windows.Any(window => window.Contains(x, y));
        }

        /// <summary>1 マスごとの境目に、窓の端を足した切れ目。両端に、外側を調べるための余分を付ける。</summary>
        private float[] CutsAlong(int length, Func<WallSide, bool> isAlong)
        {
            return Enumerable.Range(-1, length + 3).Select(cell => (float)cell)
                .Concat(plan.Windows.Where(window => isAlong(window.Side)).SelectMany(window => new[] { window.From, window.To }))
                .Distinct().OrderBy(cut => cut).ToArray();
        }

        private static float Middle(float[] cuts, int index) => index < 0 || index >= cuts.Length - 1 ? -1000f : (cuts[index] + cuts[index + 1]) / 2f;
    }
}
