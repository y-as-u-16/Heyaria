using UnityEngine;

namespace Heyaria.View
{
    internal static class SceneObjects
    {
        /// <summary>エディタの単体テストでは <see cref="Object.Destroy(Object)"/> が使えないので、すぐに消す。</summary>
        public static void Destroy(Object target)
        {
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }
    }
}
