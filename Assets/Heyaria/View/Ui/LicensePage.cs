using System.Collections.Generic;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>使っているソフトウェアのライセンスを読む画面。開いている間は画面全体を覆い、部屋を操作させない。</summary>
    internal sealed class LicensePage
    {
        private readonly VisualElement root;
        private readonly ScrollView body;

        /// <param name="parent">画面いっぱいの部品。ほかの部品を覆うため、最後に作る。</param>
        /// <param name="notices">載せる一覧。空なら、読み込めなかったことを画面に出す。</param>
        public LicensePage(VisualElement parent, IReadOnlyList<LicenseNotice> notices)
        {
            root = UiParts.Add(parent, new VisualElement(), "license", UiParts.HiddenClass);
            var header = UiParts.Add(root, new VisualElement(), "license-header");
            UiParts.Add(header, new Label("ライセンス"), "license-title");
            UiParts.AddButton(header, "×", Hide).AddToClassList("decor-close");
            body = UiParts.Add(root, new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden }, "license-body");
            var decelerationRate = body.scrollDecelerationRate;
            body.RegisterCallback<PointerDownEvent>(_ => body.scrollDecelerationRate = decelerationRate, TrickleDown.TrickleDown);
            if (notices.Count == 0)
            {
                AddText("ライセンスの文を読み込めませんでした", "license-text");
                return;
            }

            AddText("このアプリは、次のソフトウェアを使って作られています。", "license-text");
            foreach (var notice in notices) AddNotice(notice);
        }

        /// <summary>前に途中まで読んでいても、いつも先頭から見せる。</summary>
        public void Show()
        {
            body.scrollOffset = Vector2.zero;
            root.RemoveFromClassList(UiParts.HiddenClass);
        }

        // はじいた勢いは隠しても残り、次に開くと文が流れる。0 にして止め、次に触れたときに戻す
        private void Hide()
        {
            body.scrollDecelerationRate = 0f;
            root.AddToClassList(UiParts.HiddenClass);
        }

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape) => UiParts.Arrange(root, insets, isLandscape);

        private void AddNotice(LicenseNotice notice)
        {
            if (notice.Title.Length > 0) AddText(notice.Title, "license-name");
            foreach (var paragraph in notice.Paragraphs) AddText(paragraph, "license-text");
        }

        // 原文の記号を、文字の飾りの指定として読ませない
        private void AddText(string text, string style) => UiParts.Add(body, new Label(text) { enableRichText = false }, style);
    }
}
