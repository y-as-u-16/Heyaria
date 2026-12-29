using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>画面全体を覆うページの土台。開いている間は、部屋を操作させない。</summary>
    internal sealed class CoverPage
    {
        private readonly VisualElement root;
        private readonly Label title;
        private readonly VisualElement close;
        private readonly PageScroll scroll;

        /// <param name="parent">画面いっぱいの部品。あとに作ったページほど手前に出る。</param>
        /// <param name="name">部品の名前。</param>
        /// <param name="onClose">× を押した。隠すのは呼ばれた側が決める。</param>
        public CoverPage(VisualElement parent, string name, Action onClose)
        {
            root = UiParts.Add(parent, new VisualElement { name = name }, "page", UiParts.HiddenClass);
            var header = UiParts.Add(root, new VisualElement(), "page-header");
            title = UiParts.Add(header, new Label(), "page-title");
            close = UiParts.AddButton(header, "×", onClose);
            close.AddToClassList("decor-close");
            scroll = UiParts.Add(root, new PageScroll(), "page-scroll");
            Body = UiParts.Add(scroll, new VisualElement(), "page-body");
        }

        /// <summary>中身を入れる所。</summary>
        public VisualElement Body { get; }

        public bool IsShown => !root.ClassListContains(UiParts.HiddenClass);

        /// <param name="titleText">見出し。</param>
        /// <param name="canClose">× で閉じられるか。</param>
        public void Show(string titleText, bool canClose = true)
        {
            title.text = titleText;
            // 消すと見出しの高さが変わるので、場所は残す
            close.style.visibility = canClose ? Visibility.Visible : Visibility.Hidden;
            scroll.ToTop();
            root.RemoveFromClassList(UiParts.HiddenClass);
        }

        public void Hide()
        {
            scroll.Stop();
            root.AddToClassList(UiParts.HiddenClass);
        }

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape) => UiParts.Arrange(root, insets, isLandscape);
    }
}
