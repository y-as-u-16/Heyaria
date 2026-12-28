using System.Collections.Generic;
using Heyaria.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heyaria.Editor
{
    /// <summary>人の目線で見る部屋を、シーンのオブジェクトとして組み立てる。</summary>
    internal sealed class EyeLevelSceneBuilder
    {
        private const float FrameThickness = 0.12f;
        private const float FrameDepth = 0.2f;

        private readonly RoomPlan plan;
        private readonly LookStyle style;
        private readonly EyeLevelMeshes meshes;
        private readonly string folder;
        private readonly uint layer;

        public EyeLevelSceneBuilder(RoomPlan plan, LookStyle style, string folder, uint layer)
        {
            this.plan = plan;
            this.style = style;
            this.folder = folder;
            this.layer = layer;
            meshes = new EyeLevelMeshes(plan);
        }

        public BakedRoom Build(string name)
        {
            var root = new GameObject(name).AddComponent<BakedRoom>();
            var finish = style.EyeLevel;
            AddBaked("Floor", new RoomMeshes(plan).Floor(), style.Finish.Floor, root.transform, hasLightmapUv: true);
            AddBaked("Walls", meshes.Walls().ToMesh("Walls"), style.Finish.Wall, root.transform);
            AddBaked("Ceiling", meshes.Ceiling().ToMesh("Ceiling"), finish.Ceiling, root.transform);
            AddBaked("Beams", meshes.Beams().ToMesh("Beams"), style.Finish.Wall, root.transform);
            AddBaked("Baseboards", meshes.Baseboards().ToMesh("Baseboards"), finish.Baseboard, root.transform);
            AddDoors(root.transform);
            AddWindows(root.transform);
            var lamps = new MeshDraft();
            foreach (var lamp in EyeLevelLamp.All) lamp.AddTo(lamps);
            AddGlowing("Lamps", lamps, "Eye Level Lamp", finish.Lamp, root.transform);

            var serialized = new SerializedObject(root);
            serialized.FindProperty("fingerprint").stringValue = BakedRoom.FingerprintOf(plan.Room);
            serialized.FillArray("surfaces", root.GetComponentsInChildren<Renderer>(true), (entry, renderer) => entry.objectReferenceValue = renderer);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private void AddDoors(Transform parent)
        {
            const float handleHeight = 0.5f, handleWidth = 0.08f, handleDepth = 0.1f, handleMargin = 0.25f;
            var boards = new MeshDraft();
            var handles = new MeshDraft();
            foreach (var (center, size) in meshes.Doors())
            {
                boards.AddFlatBox(center, size, LookPattern.OakVeneer.Size);
                var isAlongX = size.x > size.z;
                var along = isAlongX ? Vector3.right : Vector3.forward;
                // 板の両面に出るように、板より厚くする
                var handle = isAlongX ? new Vector3(handleWidth, handleHeight, size.z + handleDepth) : new Vector3(size.x + handleDepth, handleHeight, handleWidth);
                handles.AddFlatBox(center + along * (Mathf.Max(size.x, size.z) / 2f - handleMargin), handle, 1f);
            }

            AddBaked("Doors", boards.ToMesh("Doors"), style.EyeLevel.Door, parent);
            AddBaked("Door Handles", handles.ToMesh("Door Handles"), style.EyeLevel.DoorHandle, parent);
        }

        private void AddWindows(Transform parent)
        {
            const float bottom = RoomMeshes.WindowBottom, top = RoomMeshes.WindowTop, middle = (bottom + top) / 2f;
            var frames = new MeshDraft();
            var panes = new MeshDraft();
            foreach (var window in plan.Windows)
            {
                Vector3 Size(float along, float height, float deep) => window.IsAlongX ? new Vector3(along, height, deep) : new Vector3(deep, height, along);
                var length = window.To - window.From;
                foreach (var along in new[] { window.From + FrameThickness / 2f, window.Middle, window.To - FrameThickness / 2f })
                {
                    frames.AddFlatBox(window.At(along, middle), Size(FrameThickness, top - bottom, FrameDepth), 1f);
                }

                foreach (var height in new[] { bottom + FrameThickness / 2f, top - FrameThickness / 2f })
                {
                    // 縦の枠と同じ厚みにすると、重なった面がちらつく
                    frames.AddFlatBox(window.At(window.Middle, height), Size(length, FrameThickness, FrameDepth * 0.9f), 1f);
                }

                panes.AddFlatBox(window.At(window.Middle, middle), Size(length, top - bottom, 0.02f), 1f);
            }

            AddBaked("Window Frames", frames.ToMesh("Window Frames"), style.Finish.WindowFrame, parent);
            AddGlowing("Window Panes", panes, "Eye Level Pane", style.EyeLevel.Pane, parent);
        }

        /// <summary>自分で光って見える面。窓の光と照明の光は別に焼き込むので、影も作らない。</summary>
        private void AddGlowing(string name, MeshDraft draft, string materialName, Color color, Transform parent)
        {
            Add(name, draft.ToMesh(name), LookAssets.SaveUnlit(style, materialName, color), parent);
        }

        private void AddBaked(string name, Mesh mesh, LookMaterial material, Transform parent, bool hasLightmapUv = false)
        {
            if (!hasLightmapUv) RoomSceneBuilder.AddLightmapUv(mesh);
            var renderer = Add(name, mesh, LookAssets.Load(style, material), parent);
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.ContributeGI);
        }

        private Renderer Add(string name, Mesh mesh, Material material, Transform parent)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = LookAssets.Save(mesh, $"{folder}/{name}.asset");
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderingLayerMask = layer;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            return renderer;
        }
    }
}
