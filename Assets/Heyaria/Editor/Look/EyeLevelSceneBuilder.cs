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
        private readonly RoomPlan plan;
        private readonly LookStyle style;
        private readonly string folder;
        private readonly uint layer;
        private readonly uint furnitureLayer;

        public EyeLevelSceneBuilder(RoomPlan plan, LookStyle style, string folder, uint layer, uint furnitureLayer)
        {
            this.plan = plan;
            this.style = style;
            this.folder = folder;
            this.layer = layer;
            this.furnitureLayer = furnitureLayer;
        }

        public BakedRoom Build(string name)
        {
            var root = new GameObject(name).AddComponent<BakedRoom>();
            var finish = style.EyeLevel;
            var parts = EyeLevelParts.All(plan, finish);
            // 梁の無い間取りもある
            Renderer AddPart(string part, LookMaterial material) => parts[part].IsEmpty ? null : AddBaked(part, parts[part].ToMesh(part), material, root.transform);

            var floor = AddBaked("Floor", new RoomMeshes(plan).Floor(), style.Finish.Floor, root.transform, hasLightmapUv: true);
            var walls = AddPart(EyeLevelParts.Walls, style.Finish.Wall);
            AddPart(EyeLevelParts.Ceiling, finish.Ceiling);
            AddPart(EyeLevelParts.Beams, style.Finish.Wall);
            AddPart(EyeLevelParts.Baseboards, finish.Baseboard);
            AddPart(EyeLevelParts.Trims, finish.Baseboard);
            foreach (var surface in new[] { floor, walls }) AddShadow(surface, root.transform);
            AddPart(EyeLevelParts.Doors, finish.Door);
            AddPart(EyeLevelParts.DoorHandles, finish.DoorHandle);
            AddPart(EyeLevelParts.WindowFrames, style.Finish.WindowFrame);
            AddPart(EyeLevelParts.Rails, finish.Rail);
            AddCurtains(parts[EyeLevelParts.Curtains], finish.Curtain, root.transform);
            AddGlowing(EyeLevelParts.Outside, parts, LookAssets.SavePicture(style, "Eye Level Outside", finish.OutsidePicture, finish.Outside), root.transform);
            AddGlowing(EyeLevelParts.Lamps, parts, LookAssets.SaveGradient(style, "Eye Level Lamp", finish.Lamp, finish.LampEdge), root.transform);

            var serialized = new SerializedObject(root);
            serialized.FindProperty("fingerprint").stringValue = BakedRoom.FingerprintOf(plan.Room);
            serialized.FillArray("surfaces", root.GetComponentsInChildren<Renderer>(true), (entry, renderer) => entry.objectReferenceValue = renderer);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        /// <summary>ひだは細かく、焼き込むと黒くにじむので、家具と同じ光で照らす。</summary>
        private void AddCurtains(MeshDraft draft, LookMaterial cloth, Transform parent)
        {
            var renderer = Add(EyeLevelParts.Curtains, draft.ToMesh(EyeLevelParts.Curtains), LookAssets.Load(style, cloth), parent);
            renderer.renderingLayerMask = layer | furnitureLayer;
            RoomBaker.BlockLightOnly(renderer);
        }

        /// <summary>家具の影を受ける面。床や壁と同じ形を重ねる。</summary>
        private void AddShadow(Renderer surface, Transform parent)
        {
            var shadow = new GameObject($"{surface.name} Shadow", typeof(MeshFilter), typeof(MeshRenderer));
            shadow.transform.SetParent(parent, false);
            shadow.GetComponent<MeshFilter>().sharedMesh = surface.GetComponent<MeshFilter>().sharedMesh;
            var renderer = shadow.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = LookAssets.SaveRoomShadow();
            renderer.renderingLayerMask = layer;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>自分で光って見える面。照明や空の光は別に焼き込むので、焼き込みには加えない。</summary>
        private void AddGlowing(string part, IReadOnlyDictionary<string, MeshDraft> parts, Material material, Transform parent)
        {
            Add(part, parts[part].ToMesh(part), material, parent);
        }

        private Renderer AddBaked(string name, Mesh mesh, LookMaterial material, Transform parent, bool hasLightmapUv = false)
        {
            if (!hasLightmapUv) RoomSceneBuilder.AddLightmapUv(mesh);
            var renderer = Add(name, mesh, LookAssets.Load(style, material), parent);
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.ContributeGI);
            return renderer;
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
