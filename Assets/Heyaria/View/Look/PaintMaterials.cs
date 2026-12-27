using System;
using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>色替えしたマテリアル。同じ色の家具どうしは共有する。</summary>
    internal sealed class PaintMaterials : IDisposable
    {
        private readonly Dictionary<(Material, Color), Material> painted = new Dictionary<(Material, Color), Material>();

        public Material Paint(Material original, Color tint)
        {
            if (painted.TryGetValue((original, tint), out var material)) return material;

            material = new Material(original) { color = tint };
            painted.Add((original, tint), material);
            return material;
        }

        public void Dispose()
        {
            foreach (var material in painted.Values) SceneObjects.Destroy(material);
            painted.Clear();
        }
    }
}
