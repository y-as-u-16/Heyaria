using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>人の目線の部屋の部品の形。保存した形と比べて作り直し忘れを見つけられるように、シーンには触れずに作る。</summary>
    internal static class EyeLevelParts
    {
        public const string Walls = "Walls";
        public const string Ceiling = "Ceiling";
        public const string Beams = "Beams";
        public const string Baseboards = "Baseboards";
        public const string Trims = "Trims";
        public const string Doors = "Doors";
        public const string DoorHandles = "Door Handles";
        public const string WindowFrames = "Window Frames";
        public const string Rails = "Rails";
        public const string Curtains = "Curtains";
        public const string Outside = "Outside";
        public const string Lamps = "Lamps";

        private const float FrameThickness = 0.12f;
        private const float FrameDepth = 0.2f;

        public static IReadOnlyDictionary<string, MeshDraft> All(RoomPlan plan, EyeLevelFinish finish)
        {
            var meshes = new EyeLevelMeshes(plan);
            var parts = new Dictionary<string, MeshDraft>
            {
                { Walls, meshes.Walls() },
                { Ceiling, meshes.Ceiling() },
                { Beams, meshes.Beams() },
                { Baseboards, meshes.Baseboards() },
                { Trims, meshes.Trims() },
                { Doors, new MeshDraft() },
                { DoorHandles, new MeshDraft() },
                { WindowFrames, new MeshDraft() },
                { Rails, new MeshDraft() },
                { Curtains, new MeshDraft() },
                { Outside, new MeshDraft() },
                { Lamps, new MeshDraft() },
            };
            foreach (var (center, size) in meshes.Doors()) AddDoor(parts[Doors], parts[DoorHandles], center, size);
            foreach (var window in plan.Windows)
            {
                AddFrame(parts[WindowFrames], window);
                EyeLevelOutside.AddRailTo(parts[Rails], window);
                EyeLevelCurtain.AddTo(parts[Curtains], window, finish.Curtain.Pattern.Size);
            }

            foreach (var windows in plan.Windows.GroupBy(window => (window.Side, window.Line))) EyeLevelOutside.AddPictureTo(parts[Outside], windows.ToList());
            foreach (var lamp in EyeLevelLamp.For(plan.Room.Id)) lamp.AddTo(parts[Lamps]);
            return parts;
        }

        private static void AddDoor(MeshDraft boards, MeshDraft handles, Vector3 center, Vector3 size)
        {
            const float handleHeight = 0.5f, handleWidth = 0.08f, handleDepth = 0.1f, handleMargin = 0.25f;
            boards.AddFlatBox(center, size, LookPattern.OakVeneer.Size);
            var isAlongX = size.x > size.z;
            var along = isAlongX ? Vector3.right : Vector3.forward;
            // 板の両面に出るように、板より厚くする
            var handle = isAlongX ? new Vector3(handleWidth, handleHeight, size.z + handleDepth) : new Vector3(size.x + handleDepth, handleHeight, handleWidth);
            handles.AddFlatBox(center + along * (Mathf.Max(size.x, size.z) / 2f - handleMargin), handle, 1f);
        }

        private static void AddFrame(MeshDraft frames, WindowOpening window)
        {
            const float bottom = RoomMeshes.WindowBottom, top = RoomMeshes.WindowTop, middle = (bottom + top) / 2f;
            Vector3 Size(float along, float height, float deep) => window.IsAlongX ? new Vector3(along, height, deep) : new Vector3(deep, height, along);
            foreach (var along in new[] { window.From + FrameThickness / 2f, window.Middle, window.To - FrameThickness / 2f })
            {
                frames.AddFlatBox(window.At(along, middle), Size(FrameThickness, top - bottom, FrameDepth), 1f);
            }

            foreach (var height in new[] { bottom + FrameThickness / 2f, top - FrameThickness / 2f })
            {
                // 縦の枠と同じ厚みにすると、重なった面がちらつく
                frames.AddFlatBox(window.At(window.Middle, height), Size(window.To - window.From, FrameThickness, FrameDepth * 0.9f), 1f);
            }
        }
    }
}
