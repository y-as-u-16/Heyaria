using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Heyaria.View
{
    /// <summary>「置けない・通れない」を示す赤いマテリアル。元の凹凸は残し、模様は消す。</summary>
    internal sealed class ProblemMaterials : IDisposable
    {
        private readonly Dictionary<Material, Material> reds = new Dictionary<Material, Material>();

        public Material[] Redden(IEnumerable<Material> originals) => originals.Select(Redden).ToArray();

        public void Dispose()
        {
            foreach (var red in reds.Values) Object.Destroy(red);
            reds.Clear();
        }

        private Material Redden(Material original)
        {
            if (reds.TryGetValue(original, out var red)) return red;

            red = new Material(original) { mainTexture = null, color = BlockColors.Problem };
            reds.Add(original, red);
            return red;
        }
    }
}
