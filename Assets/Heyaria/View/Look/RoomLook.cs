using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heyaria.View
{
    /// <summary>
    /// 雰囲気 1 組分の、部屋の材質と焼き込んだ光と家具の見た目。部屋の形は、どの雰囲気でも同じものを使い回す。
    /// メニューの Heyaria > 部屋の見た目を作り直す が作るので、手では直さない。
    /// </summary>
    public sealed class RoomLook : ScriptableObject
    {
        [Serializable]
        private struct Surface
        {
            public Material material;
            public int lightmapIndex;
            public Vector4 lightmapScaleOffset;
        }

        [SerializeField] private string styleId = "";
        [SerializeField] private FurnitureModelCatalog furniture;
        [SerializeField] private Texture2D thumbnail;
        [SerializeField] private Color background;
        [SerializeField] private Quaternion lightRotation = Quaternion.identity;
        [SerializeField] private Color lightColor;
        [SerializeField] private float lightIntensity;

        // 上から見る部屋には影を受ける面が無いので、人の目線だけで使う
        [SerializeField] private bool castsShadows;
        [SerializeField] private Surface[] surfaces = Array.Empty<Surface>();
        [SerializeField] private Texture2D[] lightmaps = Array.Empty<Texture2D>();
        [SerializeField] private LightProbes lightProbes;
        [SerializeField] private Texture reflection;

        // 人の目線で見られるように作っていない雰囲気では null
        [SerializeField] private RoomLook eyeLevel;

        /// <summary>雰囲気に合う見た目を探す。まだ作っていなければ null を返す。</summary>
        internal static RoomLook Find(IEnumerable<RoomLook> looks, RoomStyle style) => looks.FirstOrDefault(look => look != null && look.StyleId == style.Id);

        public string StyleId => styleId;

        public FurnitureModelCatalog Furniture => furniture;

        /// <summary>雰囲気を選ぶときに見せる、小さな絵。</summary>
        public Texture2D Thumbnail => thumbnail;

        /// <summary>人の目線で見るときの、部屋と光の見た目。まだ作っていなければ null。</summary>
        public RoomLook EyeLevel => eyeLevel;

        /// <summary>床や壁を着せ替える。<paramref name="renderers"/> は、焼き込んだときと同じ並びにする。</summary>
        internal void Dress(IReadOnlyList<Renderer> renderers)
        {
            for (var i = 0; i < Mathf.Min(renderers.Count, surfaces.Length); i++)
            {
                renderers[i].sharedMaterial = surfaces[i].material;
                renderers[i].lightmapIndex = surfaces[i].lightmapIndex;
                renderers[i].lightmapScaleOffset = surfaces[i].lightmapScaleOffset;
            }
        }

        /// <summary>焼き込んだ光と、家具を照らす光と、部屋の外側の色に入れ替える。</summary>
        internal void LightUp(Light furnitureLight, Camera camera)
        {
            LightmapSettings.lightmaps = lightmaps.Select(texture => new LightmapData { lightmapColor = texture }).ToArray();
            LightmapSettings.lightProbes = lightProbes;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = reflection;
            furnitureLight.transform.rotation = lightRotation;
            furnitureLight.color = lightColor;
            furnitureLight.intensity = lightIntensity;
            furnitureLight.shadows = castsShadows ? LightShadows.Soft : LightShadows.None;
            camera.backgroundColor = background;
        }
    }
}
