using System;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>引き渡した部屋の写真と、住む人のセリフ。引き渡した直後と、アルバムから開いたときに使う。</summary>
    internal sealed class StoryPage
    {
        private readonly CoverPage page;
        private Texture2D photo;

        public StoryPage(VisualElement parent) => page = new CoverPage(parent, "story", Hide);

        /// <summary>引き渡したあと、ほかの依頼を見る。</summary>
        public event Action RequestsRequested;

        /// <param name="entry">引き渡した記録。</param>
        /// <param name="newPhoto">写真。隠すときにこのページが捨てる。無ければ null。</param>
        /// <param name="isJustNow">引き渡した直後か。</param>
        /// <param name="notice">先に知らせること。無ければ空。</param>
        /// <param name="arrival">届いたお礼と、開いた依頼。</param>
        public void Show(AlbumEntry entry, Texture2D newPhoto, bool isJustNow, string notice, GiftArrival arrival)
        {
            Clear();
            photo = newPhoto;
            if (notice.Length > 0) UiParts.AddProse(page.Body, notice, "page-notice");
            if (photo == null) UiParts.Add(page.Body, new Label("写真はありません"), "page-text");
            else UiParts.Add(page.Body, new VisualElement(), "story-photo").style.backgroundImage = photo;
            var speech = UiParts.Add(page.Body, new VisualElement(), "page-speech");
            foreach (var line in entry.Speech) UiParts.AddProse(speech, line, "speech-line");
            GiftNews.AddTo(page.Body, arrival);
            UiParts.Add(page.Body, new Label($"かなえた希望（{entry.GrantedWishes.Count}）"), "page-lead");
            foreach (var wish in entry.GrantedWishes) AddGranted(wish);
            if (isJustNow) AddNextSteps();
            else UiParts.Add(page.Body, new Label($"{entry.Date} に引き渡し"), "page-text");
            page.Show(isJustNow ? $"{entry.Name}に引き渡しました" : entry.Name);
        }

        public void Hide()
        {
            page.Hide();
            Clear();
        }

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape) => page.Arrange(insets, isLandscape);

        private void AddGranted(string wish)
        {
            var row = UiParts.Add(page.Body, new VisualElement(), "wish");
            UiParts.Add(row, new WishTick { IsGranted = true });
            UiParts.Add(row, new Label(wish) { enableRichText = false }, "wish-text");
        }

        private void AddNextSteps()
        {
            var next = UiParts.AddButton(page.Body, "ほかの依頼を見る", () =>
            {
                Hide();
                RequestsRequested?.Invoke();
            });
            next.AddToClassList("page-button");
            next.AddToClassList("page-main");
            UiParts.AddButton(page.Body, "この部屋をもっと飾る", Hide).AddToClassList("page-button");
        }

        private void Clear()
        {
            page.Body.Clear();
            if (photo != null) SceneObjects.Destroy(photo);
            photo = null;
        }
    }
}
