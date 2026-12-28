using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Heyaria.Editor
{
    /// <summary>窓からの光を、床と壁にはライトマップ、動かす家具にはライトプローブとして焼き込む。</summary>
    internal static class RoomBaker
    {
        /// <summary>上から見る部屋の、ライトマップの細かさ。</summary>
        private const float TexelsPerCell = 14f;
        private static readonly WallSide[] SunnySides = { WallSide.North, WallSide.West };
        private static readonly float[] ProbeHeights = { 0.3f, 1.4f, 2.9f };

        public static void Bake(RoomPlan plan, LookStyle style, Transform room, string settingsPath)
        {
            AddProbes(plan, room);
            SetSky(style);
            Lightmapping.lightingSettings = LookAssets.Save(CreateSettings(TexelsPerCell), settingsPath);

            var sun = CreateSun(style.Light, style.Light.SunIntensity);
            var blockers = CreateBlockers(plan, style);
            try
            {
                if (!Lightmapping.Bake()) throw new System.InvalidOperationException("光の焼き込みに失敗しました");
            }
            finally
            {
                Object.DestroyImmediate(sun);
                Object.DestroyImmediate(blockers);
            }
        }

        public static void AddProbes(RoomPlan plan, Transform room)
        {
            var group = new GameObject("Light Probes").AddComponent<LightProbeGroup>();
            group.transform.SetParent(room, false);
            var positions = new List<Vector3>();
            for (var y = 0; y < plan.Map.Depth; y++)
            {
                for (var x = 0; x < plan.Map.Width; x++)
                {
                    if ((x + y) % 2 != 0 || plan.KindAt(x + 0.5f, y + 0.5f) != CellKind.Floor) continue;

                    positions.AddRange(ProbeHeights.Select(height => new Vector3(x + 0.5f, height, -(y + 0.5f))));
                }
            }

            group.probePositions = positions.ToArray();
        }

        public static void SetSky(LookStyle style)
        {
            var sky = new Material(Shader.Find("Skybox/Panoramic")) { mainTexture = LookAssets.LoadSky(style.Light.Sky) };
            // 画像に写った窓の光も、日差しと同じ側から来るようにする
            sky.SetFloat("_Rotation", 180f);
            sky.SetColor("_Tint", style.Light.SkyTint);
            RenderSettings.skybox = LookAssets.Save(sky, LookAssets.PathOf(style, "Sky"));
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = style.Light.SkyIntensity;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.defaultReflectionResolution = 128;
        }

        public static LightingSettings CreateSettings(float texelsPerCell)
        {
            return new LightingSettings
            {
                name = "Lighting",
                bakedGI = true,
                realtimeGI = false,
                lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                directionalityMode = LightmapsMode.NonDirectional,
                lightmapResolution = texelsPerCell,
                lightmapMaxSize = 1024,
                lightmapPadding = 4,
                directSampleCount = 64,
                indirectSampleCount = 1024,
                environmentSampleCount = 512,
                maxBounces = 4,
                filteringMode = LightingSettings.FilterMode.Auto,
            };
        }

        public static GameObject CreateSun(RoomLight room, float intensity)
        {
            var light = new GameObject("Baked Sun", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.lightmapBakeType = LightmapBakeType.Baked;
            light.transform.rotation = room.SunRotation;
            light.color = room.SunColor;
            light.intensity = intensity;
            light.shadows = LightShadows.Soft;
            light.shadowAngle = 2f;
            return light.gameObject;
        }

        /// <summary>光はさえぎるが、自分の分のライトマップは作らない。壁の切り口は、ふたが無いと壁の中に入った光が継ぎ目ににじむ。</summary>
        public static void BlockLightOnly(Renderer renderer)
        {
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.ContributeGI);
            ((MeshRenderer)renderer).receiveGI = ReceiveGI.LightProbes;
        }

        private static GameObject CreateBlockers(RoomPlan plan, LookStyle style)
        {
            var root = new GameObject("Light Blockers");
            var walls = new RoomMeshes(plan).LightBlockers(SunnySides);
            foreach (var draft in new[] { walls.Sides, walls.Caps })
            {
                var part = new GameObject("Blocker", typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(root.transform, false);
                part.GetComponent<MeshFilter>().sharedMesh = draft.ToMesh("Light Blocker");
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = LookAssets.Load(style, style.Finish.Wall);
                BlockLightOnly(renderer);
            }

            return root;
        }
    }
}
