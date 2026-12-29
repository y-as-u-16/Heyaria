using System;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>始める前に読む、住む人の手紙と希望。</summary>
    internal sealed class LetterPage
    {
        private readonly CoverPage page;

        public LetterPage(VisualElement parent) => page = new CoverPage(parent, "letter", Hide);

        /// <summary>この依頼の部屋を飾り始める。</summary>
        public event Action<ResidentRequest> Started;

        /// <param name="request">依頼。</param>
        /// <param name="isStarted">途中まで飾ってあるか。</param>
        public void Show(ResidentRequest request, bool isStarted)
        {
            page.Body.Clear();
            UiParts.Add(page.Body, new Label(request.Title), "page-lead");
            UiParts.Add(page.Body, new Label(request.Letter), "page-speech");
            foreach (var wish in request.Wishes) UiParts.Add(page.Body, new WishRow(wish));
            UiParts.Add(page.Body, new Label("「必ず」の希望がかなうと、引き渡せます。迷ったら、希望をタップするとヒントが見られます。"), "page-text");
            var start = UiParts.AddButton(page.Body, isStarted ? "つづきから飾る" : "この部屋を飾る", () => Started?.Invoke(request));
            start.AddToClassList("page-button");
            start.AddToClassList("page-main");
            page.Show($"{request.Name}の依頼");
        }

        public void Hide() => page.Hide();

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape) => page.Arrange(insets, isLandscape);
    }
}
