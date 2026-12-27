using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using Heyaria.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heyaria.Editor
{
    /// <summary>部屋の床・壁・窓・印を、シーンのオブジェクトとして組み立てる。</summary>
    internal sealed class RoomSceneBuilder
    {
        private const float FrameThickness = 0.09f;
        private const float MarkHeight = 0.02f;

        // ぴったり重ねると、低い壁の切り口が継ぎ目に白い線で見える
        private const float SeamOverlap = 0.004f;

        private static readonly Color CapColor = new Color(0.92f, 0.905f, 0.88f);
        private static readonly Color BaseboardColor = new Color(0.82f, 0.79f, 0.75f);
        private static readonly Color GlassColor = new Color(0.78f, 0.9f, 0.98f, 0.45f);
        private static readonly Color BeamColor = new Color(0.25f, 0.18f, 0.12f, 0.28f);
        private static readonly Color BlockedColor = new Color(0.86f, 0.12f, 0.12f, 0.75f);

        private readonly RoomPlan plan;
        private readonly RoomMeshes meshes;
        private readonly string folder;
        private readonly uint layer;
        private readonly Material cap;
        private readonly Material baseboard;
        private readonly Material glass;
        private readonly Material beam;
        private readonly Material blocked;

        public RoomSceneBuilder(RoomPlan plan, string folder, uint layer)
        {
            this.plan = plan;
            this.folder = folder;
            this.layer = layer;
            meshes = new RoomMeshes(plan);
            cap = SaveUnlit("Wall Cap", CapColor);
            baseboard = SaveUnlit("Baseboard", BaseboardColor);
            glass = SaveUnlit("Glass", GlassColor);
            beam = SaveUnlit("Beam Mark", BeamColor);
            blocked = SaveUnlit("Blocked Mark", BlockedColor);
        }

        public BakedRoom Build(string name)
        {
            var root = new GameObject(name).AddComponent<BakedRoom>();
            AddBaked("Floor", meshes.Floor(), LookMaterial.Floor, root.transform, hasLightmapUv: true);
            AddWalls("Low Walls", meshes.LowWalls(), root.transform, 0f);
            AddBaseboards(root.transform);
            AddDoormat(root.transform);
            foreach (var window in plan.Windows) AddWindow(window, root.transform, RoomMeshes.WindowBottom, RoomMeshes.LowWallHeight, 0f);

            var tallWalls = RoomPlan.Sides.Select(side => (Side: side, Root: AddTallWalls(side, root.transform))).Where(wall => wall.Root != null).ToList();
            foreach (var cells in MapBlocks.Split(plan.Map).Where(block => block.Kind == CellKind.Beam).Select(block => block.Cells)) AddMark("Beam", cells, beam, root.transform);
            var marks = plan.Room.Goals.SelectMany(goal => goal.Cells.Select(cell => (goal.Id, Renderer: AddMark($"Goal {goal.Id}", new CellRect(cell, 1, 1), blocked, root.transform)))).ToList();
            foreach (var mark in marks) mark.Renderer.enabled = false;

            var serialized = new SerializedObject(root);
            serialized.FindProperty("fingerprint").stringValue = BakedRoom.FingerprintOf(plan.Room);
            serialized.FillArray("tallWalls", tallWalls, (entry, wall) =>
            {
                entry.FindPropertyRelative("root").objectReferenceValue = wall.Root;
                entry.FindPropertyRelative("outward").vector3Value = RoomPlan.OutwardOf(wall.Side);
            });
            serialized.FillArray("goalMarks", marks, (entry, mark) =>
            {
                entry.FindPropertyRelative("goalId").stringValue = mark.Id;
                entry.FindPropertyRelative("renderer").objectReferenceValue = mark.Renderer;
            });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private Transform AddTallWalls(WallSide side, Transform parent)
        {
            var walls = meshes.TallWalls(side);
            if (walls.Sides.IsEmpty) return null;

            // 低い壁の上から伸び縮みさせるので、原点をそこに置く
            var root = new GameObject($"Tall Walls {side}").transform;
            root.SetParent(parent, false);
            root.localPosition = Vector3.up * (RoomMeshes.LowWallHeight - SeamOverlap);
            AddWalls($"Walls {side}", walls, root, -RoomMeshes.LowWallHeight);
            foreach (var window in plan.Windows.Where(window => window.Side == side)) AddWindow(window, root, RoomMeshes.LowWallHeight, RoomMeshes.WindowTop, -RoomMeshes.LowWallHeight);
            return root;
        }

        private void AddWalls(string name, WallMeshes walls, Transform parent, float offsetY)
        {
            AddBaked($"{name} Sides", walls.Sides.ToMesh(name), LookMaterial.Wall, parent, offsetY);
            var caps = Add($"{name} Caps", walls.Caps.ToMesh($"{name} Caps"), cap, parent, offsetY);
            RoomBaker.BlockLightOnly(caps);
        }

        /// <summary>壁と床の境目の細い板。</summary>
        private void AddBaseboards(Transform parent)
        {
            const float height = 0.16f, thickness = 0.05f;
            var draft = new MeshDraft();
            for (var y = 0; y < plan.Map.Depth; y++)
            {
                for (var x = 0; x < plan.Map.Width; x++)
                {
                    if (!IsFloor(x, y)) continue;

                    foreach (var side in RoomPlan.Sides)
                    {
                        var outward = RoomPlan.OutwardOf(side);
                        var wallX = x + (int)outward.x;
                        var wallY = y - (int)outward.z;
                        if (plan.KindAt(wallX + 0.5f, wallY + 0.5f) != CellKind.Wall || IsAtWindow(x, y, side)) continue;

                        var center = new Vector3(x + 0.5f, height / 2f, -(y + 0.5f)) + outward * (0.5f - thickness / 2f);
                        var size = outward.x == 0f ? new Vector3(1f, height, thickness) : new Vector3(thickness, height, 1f);
                        draft.AddFlatBox(center, size, 1f);
                    }
                }
            }

            Add("Baseboards", draft.ToMesh("Baseboards"), baseboard, parent, 0f);
        }

        private void AddDoormat(Transform parent)
        {
            const float margin = 0.08f, height = 0.05f;
            var bounds = BoardSpace.BoundsOf(new CellRect(plan.Room.Entrance, plan.Room.PassageWidth, plan.Room.PassageWidth), height);
            var draft = new MeshDraft();
            new RoundedBox(bounds.center, bounds.size - new Vector3(margin, 0f, margin) * 2f, 0.02f).AddTo(draft, 0, 1f);
            AddBaked("Doormat", draft.ToMesh("Doormat"), LookMaterial.Doormat, parent);
        }

        private void AddWindow(WindowOpening window, Transform parent, float bottom, float top, float offsetY)
        {
            var outward = RoomPlan.OutwardOf(window.Side);
            var isAlongX = outward.x == 0f;
            var wall = WallCenterOf(window);
            Vector3 At(float along, float height) => isAlongX ? new Vector3(along, height, wall) : new Vector3(wall, height, -along);
            Vector3 Size(float along, float height, float deep) => isAlongX ? new Vector3(along, height, deep) : new Vector3(deep, height, along);

            var frame = new MeshDraft();
            var middle = (window.From + window.To) / 2f;
            var length = window.To - window.From;
            foreach (var along in new[] { window.From + FrameThickness / 2f, middle, window.To - FrameThickness / 2f })
            {
                frame.AddFlatBox(At(along, (bottom + top) / 2f), Size(FrameThickness, top - bottom, 0.3f), 1f);
            }

            var isUpper = top > RoomMeshes.LowWallHeight;
            var rail = isUpper ? top - FrameThickness / 2f : bottom + FrameThickness / 2f;
            frame.AddFlatBox(At(middle, rail), Size(length, FrameThickness, 0.3f), 1f);
            var part = isUpper ? "Upper" : "Lower";
            var frameObject = AddBaked($"Window {window.GoalId} {part}", frame.ToMesh($"Window {window.GoalId} {part}"), LookMaterial.WindowFrame, parent, offsetY);

            var pane = new MeshDraft();
            pane.AddFlatBox(At(middle, (bottom + top) / 2f), Size(length - FrameThickness, top - bottom, 0.02f), 1f);
            Add($"Glass {window.GoalId} {part}", pane.ToMesh($"Glass {window.GoalId} {part}"), glass, frameObject.transform, 0f);
        }

        /// <summary>窓のある壁の厚みの中央。North と South では Z、West と East では X。</summary>
        private float WallCenterOf(WindowOpening window)
        {
            var cell = plan.Room.Goals.First(goal => goal.Id == window.GoalId).Cells
                .First(candidate => IsAtWindow(candidate.X, candidate.Y, window.Side));
            var outward = RoomPlan.OutwardOf(window.Side);
            return outward.x == 0f ? -(cell.Y + 0.5f) + outward.z : cell.X + 0.5f + outward.x;
        }

        private bool IsFloor(int x, int y)
        {
            var kind = plan.KindAt(x + 0.5f, y + 0.5f);
            return kind == CellKind.Floor || kind == CellKind.Beam;
        }

        private bool IsAtWindow(int x, int y, WallSide side)
        {
            var outward = RoomPlan.OutwardOf(side);
            var along = (outward.x == 0f ? x : y) + 0.5f;
            var isOuterWall = plan.SideOf(new GridPoint(x + (int)outward.x, y - (int)outward.z)) == side;
            return isOuterWall && plan.Windows.Any(window => window.Contains(side, along));
        }

        private Renderer AddMark(string name, CellRect cells, Material material, Transform parent)
        {
            var draft = new MeshDraft();
            var corner = new Vector3(cells.TopLeft.X, MarkHeight, -(cells.TopLeft.Y + cells.Depth));
            draft.AddFlatQuad(0, corner, Vector3.right * cells.Width, Vector3.forward * cells.Depth, 1f);
            return Add($"{name} {cells.TopLeft.X}-{cells.TopLeft.Y}", draft.ToMesh(name), material, parent, 0f);
        }

        private Renderer AddBaked(string name, Mesh mesh, LookMaterial material, Transform parent, float offsetY = 0f, bool hasLightmapUv = false)
        {
            if (!hasLightmapUv) AddLightmapUv(mesh);
            var renderer = Add(name, mesh, LookAssets.Load(material), parent, offsetY);
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.ContributeGI);
            return renderer;
        }

        private static void AddLightmapUv(Mesh mesh)
        {
            UnwrapParam.SetDefaults(out var settings);
            // 既定のすき間では、日の当たる外壁の明るさが、部屋の中の壁の縁ににじむ
            settings.packMargin = 0.016f;
            Unwrapping.GenerateSecondaryUVSet(mesh, settings);
        }

        private Renderer Add(string name, Mesh mesh, Material material, Transform parent, float offsetY)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.localPosition = Vector3.up * offsetY;
            part.GetComponent<MeshFilter>().sharedMesh = LookAssets.Save(mesh, $"{folder}/{name}.asset");
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderingLayerMask = layer;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            return renderer;
        }

        private static Material SaveUnlit(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name, color = color };
            if (color.a < 1f)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
            }

            return LookAssets.Save(material, $"{LookAssets.Root}/Materials/{name}.mat");
        }
    }
}
