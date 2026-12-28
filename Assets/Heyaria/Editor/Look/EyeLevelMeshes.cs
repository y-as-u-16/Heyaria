using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using Heyaria.View;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>人の目線で見る部屋の、天井まである壁・天井・梁・玄関。部屋の中から見える面だけを作る。</summary>
    internal sealed class EyeLevelMeshes
    {
        public const float CeilingHeight = 3.9f;

        // 背の高い家具（2.8）は梁の下に置けないので、それより低く下げる
        private const float BeamBottom = 2.7f;
        private const float BaseboardHeight = 0.16f;
        private const float BaseboardThickness = 0.05f;
        private const float CasingWidth = 0.13f;

        // 家具の胴と壁のすき間（0.07）より薄くする。取っ手などの出っ張りは、壁に向けると当たることがある
        private const float CasingThickness = 0.065f;
        private const float CorniceHeight = 0.09f;
        private const float RevealDepth = 0.5f;
        private const float DoorTop = 2.85f;

        private readonly RoomPlan plan;

        public EyeLevelMeshes(RoomPlan plan)
        {
            this.plan = plan;
        }

        /// <summary>壁と、窓の穴の内側と、玄関の外の面。</summary>
        public MeshDraft Walls()
        {
            var draft = new MeshDraft();
            foreach (var run in Runs())
            {
                if (run.Window is not { } window)
                {
                    AddWall(draft, run, run.From, run.To, 0f, CeilingHeight);
                    continue;
                }

                var from = Mathf.Max(run.From, window.From);
                var to = Mathf.Min(run.To, window.To);
                AddWall(draft, run, run.From, from, 0f, CeilingHeight);
                AddWall(draft, run, to, run.To, 0f, CeilingHeight);
                AddWall(draft, run, from, to, 0f, RoomMeshes.WindowBottom);
                AddWall(draft, run, from, to, RoomMeshes.WindowTop, CeilingHeight);
                AddReveal(draft, run, from, to);
            }

            return draft;
        }

        public MeshDraft Ceiling()
        {
            var draft = new MeshDraft();
            foreach (var cells in FloorBlocks())
            {
                var corner = new Vector3(cells.TopLeft.X, CeilingHeight, -cells.TopLeft.Y);
                draft.AddFlatQuad(0, corner, Vector3.right * cells.Width, Vector3.back * cells.Depth, LookPattern.WallSize);
            }

            return draft;
        }

        /// <summary>梁。間取りの b の所だけ、天井から下がる。</summary>
        public MeshDraft Beams()
        {
            var draft = new MeshDraft();
            foreach (var cells in MapBlocks.Split(plan.Map).Where(block => block.Kind == CellKind.Beam).Select(block => block.Cells))
            {
                var center = BoardSpace.CenterOf(cells) + Vector3.up * ((BeamBottom + CeilingHeight) / 2f);
                draft.AddFlatBox(center, new Vector3(cells.Width, CeilingHeight - BeamBottom, cells.Depth), LookPattern.WallSize);
            }

            return draft;
        }

        public MeshDraft Baseboards()
        {
            var draft = new MeshDraft();
            foreach (var run in Runs().Where(run => !run.IsOpening))
            {
                var spans = run.Window is { } window ? new[] { (run.From, window.From), (window.To, run.To) } : new[] { (run.From, run.To) };
                foreach (var (from, to) in spans.Where(span => span.Item2 - span.Item1 > 0.01f))
                {
                    var center = run.At((from + to) / 2f, BaseboardHeight / 2f, -BaseboardThickness / 2f);
                    draft.AddFlatBox(center, run.Size(to - from, BaseboardHeight, BaseboardThickness), 1f);
                }
            }

            return draft;
        }

        /// <summary>窓と玄関のまわりの枠と、天井との境目の細い縁。</summary>
        public MeshDraft Trims()
        {
            var draft = new MeshDraft();
            void Add(WallRun run, float from, float to, float bottom, float top, float thickness)
            {
                draft.AddFlatBox(run.At((from + to) / 2f, (bottom + top) / 2f, -thickness / 2f), run.Size(to - from, top - bottom, thickness), 1f);
            }

            void AddCasing(WallRun run, float from, float to, float top)
            {
                Add(run, from - CasingWidth, from, 0f, top + CasingWidth, CasingThickness);
                Add(run, to, to + CasingWidth, 0f, top + CasingWidth, CasingThickness);
                Add(run, from, to, top, top + CasingWidth, CasingThickness);
            }

            foreach (var run in Runs())
            {
                Add(run, run.From, run.To, CeilingHeight - CorniceHeight, CeilingHeight, BaseboardThickness);
                if (run.Window is { } window) AddCasing(run, window.From, window.To, RoomMeshes.WindowTop);
                if (!run.IsOpening) continue;

                var (middle, half) = ((run.From + run.To) / 2f, DoorWidthOf(run) / 2f);
                AddCasing(run, middle - half, middle + half, DoorTop);
            }

            return draft;
        }

        /// <summary>玄関のドアの板。</summary>
        public IEnumerable<(Vector3 Center, Vector3 Size)> Doors()
        {
            return Runs().Where(run => run.IsOpening).Select(run =>
            {
                var width = DoorWidthOf(run);
                return (run.At((run.From + run.To) / 2f, DoorTop / 2f, -0.04f), run.Size(width, DoorTop, 0.1f));
            });
        }

        private static float DoorWidthOf(WallRun run) => Mathf.Min(run.To - run.From - 0.4f, 1.7f);

        private IEnumerable<CellRect> FloorBlocks()
        {
            return MapBlocks.Split(plan.Map).Where(block => block.Kind == CellKind.Floor || block.Kind == CellKind.Beam).Select(block => block.Cells);
        }

        private static void AddWall(MeshDraft draft, WallRun run, float from, float to, float bottom, float top)
        {
            if (to - from < 0.001f || top - bottom < 0.001f) return;

            var (left, right) = run.IsRightPositive ? (from, to) : (to, from);
            var corner = run.At(left, bottom, 0f);
            draft.AddFlatQuad(0, corner, run.At(right, bottom, 0f) - corner, Vector3.up * (top - bottom), LookPattern.WallSize);
        }

        private static void AddReveal(MeshDraft draft, WallRun run, float from, float to)
        {
            const float bottom = RoomMeshes.WindowBottom, top = RoomMeshes.WindowTop;
            var inward = run.At(0f, 0f, -1f) - run.At(0f, 0f, 0f);
            void Add(Vector3 a, Vector3 b, Vector3 facing)
            {
                var deep = -inward * RevealDepth;
                var isFacing = Vector3.Dot(Vector3.Cross(deep, b - a), facing) > 0f;
                if (isFacing) draft.AddFlatQuad(0, a, b - a, deep, LookPattern.WallSize);
                else draft.AddFlatQuad(0, b, a - b, deep, LookPattern.WallSize);
            }

            var along = (run.At(1f, 0f, 0f) - run.At(0f, 0f, 0f)).normalized;
            Add(run.At(from, top, 0f), run.At(to, top, 0f), Vector3.down);
            Add(run.At(from, bottom, 0f), run.At(to, bottom, 0f), Vector3.up);
            Add(run.At(from, bottom, 0f), run.At(from, top, 0f), along);
            Add(run.At(to, bottom, 0f), run.At(to, top, 0f), -along);
        }

        /// <summary>床に面した壁を、まっすぐ続く範囲ごとにまとめる。</summary>
        private IEnumerable<WallRun> Runs()
        {
            foreach (var side in RoomPlan.Sides)
            {
                var isAlongX = side == WallSide.North || side == WallSide.South;
                var lines = isAlongX ? plan.Map.Depth : plan.Map.Width;
                var length = isAlongX ? plan.Map.Width : plan.Map.Depth;
                for (var line = 0; line < lines; line++)
                {
                    var start = 0;
                    for (var along = 1; along <= length; along++)
                    {
                        var kind = FacingKind(side, line, start);
                        if (along < length && FacingKind(side, line, along) == kind) continue;

                        if (kind != null) yield return CreateRun(side, line, start, along, kind == CellKind.Outside);
                        start = along;
                    }
                }
            }
        }

        private WallRun CreateRun(WallSide side, int line, int from, int to, bool isOpening)
        {
            var outer = line + (side == WallSide.North || side == WallSide.West ? -1 : 1);
            var windows = plan.Windows.Where(window => window.Side == side && window.Line == outer && window.Middle > from && window.Middle < to).ToList();
            return new WallRun(side, line, from, to, windows.Count > 0 ? windows[0] : (WindowOpening?)null, isOpening);
        }

        /// <summary>床のマスの、その側の隣。床が続いているか、床でなければ null。</summary>
        private CellKind? FacingKind(WallSide side, int line, int along)
        {
            var isAlongX = side == WallSide.North || side == WallSide.South;
            var x = (isAlongX ? along : line) + 0.5f;
            var y = (isAlongX ? line : along) + 0.5f;
            if (!IsFloor(plan.KindAt(x, y))) return null;

            var outward = RoomPlan.OutwardOf(side);
            var next = plan.KindAt(x + outward.x, y - outward.z);
            return IsFloor(next) ? (CellKind?)null : next;
        }

        private static bool IsFloor(CellKind kind) => kind == CellKind.Floor || kind == CellKind.Beam;

        private readonly struct WallRun
        {
            private readonly WallSide side;
            private readonly float face;

            public WallRun(WallSide side, int line, float from, float to, WindowOpening? window, bool isOpening)
            {
                this.side = side;
                face = side == WallSide.North || side == WallSide.West ? line : line + 1;
                From = from;
                To = to;
                Window = window;
                IsOpening = isOpening;
            }

            public float From { get; }

            public float To { get; }

            public WindowOpening? Window { get; }

            /// <summary>壁ではなく、建物の外につながる口（玄関）か。</summary>
            public bool IsOpening { get; }

            /// <summary>部屋の中から見て、右へ行くほど間取りの値が増えるか。</summary>
            public bool IsRightPositive => side == WallSide.North || side == WallSide.East;

            /// <param name="along">壁に沿った間取りの値。</param>
            /// <param name="height">床からの高さ。</param>
            /// <param name="outward">壁の面から外への距離。</param>
            public Vector3 At(float along, float height, float outward)
            {
                var isAlongX = side == WallSide.North || side == WallSide.South;
                var point = isAlongX ? new Vector3(along, height, -face) : new Vector3(face, height, -along);
                return point + RoomPlan.OutwardOf(side) * outward;
            }

            public Vector3 Size(float along, float height, float deep)
            {
                return side == WallSide.North || side == WallSide.South ? new Vector3(along, height, deep) : new Vector3(deep, height, along);
            }
        }
    }
}
