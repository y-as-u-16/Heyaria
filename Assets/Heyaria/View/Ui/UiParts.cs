using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>画面の部品を組み立てる手助け。</summary>
    internal static class UiParts
    {
        public const string HiddenClass = "hidden";
        private const string LandscapeClass = "landscape";
        private static readonly Regex NeverSplit = new Regex("「?[^。、！？」\\s][。、！？」]+|「[^。、！？」\\s]");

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

        /// <summary>何行にもなる文。</summary>
        public static Label AddProse(VisualElement parent, string text, params string[] classes) => Add(parent, new Label(Prose(text)), classes);

        /// <summary>行の頭に「。」や「、」が、行の終わりに「「」が来ないようにした文。</summary>
        public static string Prose(string text)
        {
            // PanelTextSettings の改行の決まりは効かない（6000.7.1f1 で確認）ので、前の文字とつなぐ。文の中の < は、飾りの指定として読ませない
            return NeverSplit.Replace(text.Replace('<', '＜'), "<nobr>$0</nobr>");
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
