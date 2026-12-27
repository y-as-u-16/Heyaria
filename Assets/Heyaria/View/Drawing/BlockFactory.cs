using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Heyaria.View
{
    /// <summary>単色の箱を作る。同じ色の箱はマテリアルを共有する。</summary>
    internal sealed class BlockFactory : IDisposable
    {
        private readonly Mesh cube;
        private readonly Material baseMaterial;
        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

        public BlockFactory(Mesh cube, Material baseMaterial)
        {
            this.cube = cube;
            this.baseMaterial = baseMaterial;
        }

        public Renderer Create(string name, Transform parent, Bounds localBounds, Color color)
        {
            var block = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            block.transform.SetParent(parent, false);
            block.transform.localPosition = localBounds.center;
            block.transform.localScale = localBounds.size;
            block.GetComponent<MeshFilter>().sharedMesh = cube;
            var renderer = block.GetComponent<Renderer>();
            // シーンの光は家具用のレイヤーだけを照らすので、既定のままでは箱に当たらない
            renderer.renderingLayerMask = uint.MaxValue;
            Paint(renderer, color);
            return renderer;
        }

        public void Paint(Renderer renderer, Color color)
        {
            if (!materials.TryGetValue(color, out var material))
            {
                material = new Material(baseMaterial) { color = color };
                materials.Add(color, material);
            }

            renderer.sharedMaterial = material;
        }

        public void Dispose()
        {
            foreach (var material in materials.Values) Object.Destroy(material);
            materials.Clear();
        }
    }
}
