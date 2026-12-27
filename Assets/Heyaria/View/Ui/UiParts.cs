using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>画面の部品を組み立てる手助け。</summary>
    internal static class UiParts
    {
        public const string HiddenClass = "hidden";
        private const string LandscapeClass = "landscape";

        public static T Add<T>(VisualElement parent, T child, params string[] classes) where T : VisualElement
        {
            foreach (var name in classes) child.AddToClassList(name);
            parent.Add(child);
            return child;
        }

        public static VisualElement AddButton(VisualElement parent, string text, Action onClick)
        {
            var button = Add(parent, new Label(text), "decor-button");
            button.AddManipulator(new Clickable(onClick));
            return button;
        }

        /// <param name="root">画面いっぱいの部品。</param>
        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public static void Arrange(VisualElement root, Vector4 insets, bool isLandscape)
        {
            root.style.paddingLeft = insets.x;
            root.style.paddingBottom = insets.y;
            root.style.paddingRight = insets.z;
            root.style.paddingTop = insets.w;
            root.EnableInClassList(LandscapeClass, isLandscape);
        }
    }
}
