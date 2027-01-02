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
        [SerializeField] private Color patternAverage = Color.white;

        public Renderer Body => body;

        public Mesh Mesh => body.GetComponent<MeshFilter>().sharedMesh;

        /// <summary>床に落ちる影の濃さ。脚だけで立つ家具は薄くする。</summary>
        public float ShadowStrength => shadowStrength;

        /// <summary>先頭のマテリアルの、模様の平均の色。</summary>
        public Color PatternAverage => patternAverage;

        /// <summary>先頭が、色替えで変える部分。</summary>
        public IReadOnlyList<Material> Materials => body.sharedMaterials;
    }
}
