using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>
    /// 家具の見た目のプレハブに付ける。原点は床の中央で、正面は Z の負の向き。
    /// 色替えできるように、色の変わる部分は 1 つのマテリアルにまとめておく。
    /// </summary>
    public sealed class FurnitureModel : MonoBehaviour
    {
        [SerializeField] private Renderer body;
        [SerializeField, Range(0f, 1f)] private float shadowStrength = 1f;

        public Renderer Body => body;

        /// <summary>床に落ちる影の濃さ。脚だけで立つ家具は薄くする。</summary>
        public float ShadowStrength => shadowStrength;

        public IReadOnlyList<Material> Materials => body.sharedMaterials;
    }
}
