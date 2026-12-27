using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Heyaria.Editor
{
    /// <summary>昼の光を、床と壁にはライトマップ、動かす家具にはライトプローブとして焼き込む。</summary>
    internal static class RoomBaker
    {
        public static readonly Quaternion SunRotation = Quaternion.Euler(38f, 155f, 0f);
        public static readonly Color SunColor = new Color(1f, 0.95f, 0.88f);

        private const float SunIntensity = 2.1f;
        private const float SkyIntensity = 1.35f;
        private const float TexelsPerCell = 14f;
        private static readonly WallSide[] SunnySides = { WallSide.North, WallSide.West };
        private static readonly float[] ProbeHeights = { 0.3f, 1.4f, 2.9f };

        public static void Bake(RoomPlan plan, Transform room, string settingsPath)
        {
            AddProbes(plan, room);
            SetSky();
            Lightmapping.lightingSettings = LookAssets.Save(CreateSettings(), settingsPath);

            var sun = CreateSun();
            var blockers = CreateBlockers(plan);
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

        private static void AddProbes(RoomPlan plan, Transform room)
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

        private static void SetSky()
        {
            var path = $"{LookAssets.Root}/Textures/unfinished_office.exr";
            var sky = new Material(Shader.Find("Skybox/Panoramic")) { mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path) };
            // 画像に写った窓の光も、日差しと同じ側から来るようにする
            sky.SetFloat("_Rotation", 180f);
            RenderSettings.skybox = LookAssets.Save(sky, $"{LookAssets.Root}/Materials/Sky.mat");
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = SkyIntensity;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.defaultReflectionResolution = 128;
        }

        private static LightingSettings CreateSettings()
        {
            return new LightingSettings
            {
                name = "Lighting",
                bakedGI = true,
                realtimeGI = false,
                lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                directionalityMode = LightmapsMode.NonDirectional,
                lightmapResolution = TexelsPerCell,
                lightmapMaxSize = 1024,
                lightmapPadding = 4,
                directSampleCount = 64,
                indirectSampleCount = 1024,
                environmentSampleCount = 512,
                maxBounces = 4,
                filteringMode = LightingSettings.FilterMode.Auto,
            };
        }

        private static GameObject CreateSun()
        {
            var light = new GameObject("Baked Sun", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.lightmapBakeType = LightmapBakeType.Baked;
            light.transform.rotation = SunRotation;
            light.color = SunColor;
            light.intensity = SunIntensity;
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

        private static GameObject CreateBlockers(RoomPlan plan)
        {
            var root = new GameObject("Light Blockers");
            var walls = new RoomMeshes(plan).LightBlockers(SunnySides);
            foreach (var draft in new[] { walls.Sides, walls.Caps })
            {
                var part = new GameObject("Blocker", typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(root.transform, false);
                part.GetComponent<MeshFilter>().sharedMesh = draft.ToMesh("Light Blocker");
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = LookAssets.Load(LookMaterial.Wall);
                BlockLightOnly(renderer);
            }

            return root;
        }
    }
}
