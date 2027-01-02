using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>引き渡した部屋の写真と、住む人のセリフ。引き渡した直後と、アルバムから開いたときに使う。</summary>
    internal sealed class StoryPage
    {
        // 住む人の言葉は多いと 13 行になり、写真と次のボタンが遠くなる
        private const int LinesAtFirst = 4;

        private readonly CoverPage page;
        private Texture2D photo;
        private Texture2D earlierPhoto;

        public StoryPage(VisualElement parent) => page = new CoverPage(parent, "story", Hide);

        /// <summary>引き渡したあと、ほかの依頼を見る。</summary>
        public event Action RequestsRequested;

        /// <param name="entry">引き渡した記録。</param>
        /// <param name="newPhoto">写真。隠すときにこのページが捨てる。無ければ null。</param>
        /// <param name="newEarlierPhoto">見比べる、前の部屋の写真。隠すときにこのページが捨てる。無ければ null。</param>
        /// <param name="isJustNow">引き渡した直後か。</param>
        /// <param name="notice">先に知らせること。無ければ空。</param>
        /// <param name="arrival">届いたお礼と、開いた依頼。</param>
        public void Show(AlbumEntry entry, Texture2D newPhoto, Texture2D newEarlierPhoto, bool isJustNow, string notice, GiftArrival arrival)
        {
            Clear();
            photo = newPhoto;
            earlierPhoto = newEarlierPhoto;
            if (notice.Length > 0) UiParts.AddProse(page.Body, notice, "page-notice");
            GiftNews.AddTo(page.Body, arrival);
            if (photo == null) UiParts.Add(page.Body, new Label("写真はありません"), "page-text");
            else if (earlierPhoto == null) UiParts.Add(page.Body, new VisualElement(), "story-photo").style.backgroundImage = photo;
            else AddComparison();
            AddSpeech(entry.Speech);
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

        /// <summary>初めの数行と最後の挨拶を見せ、残りはボタンを押すと間に出す。</summary>
        private void AddSpeech(IReadOnlyList<string> lines)
        {
            var speech = UiParts.Add(page.Body, new VisualElement(), "page-speech");
            var rest = lines.Skip(LinesAtFirst).Take(lines.Count - LinesAtFirst - 1).ToList();
            // 1 行だけなら、ボタンと同じ高さなので隠さない
            var isFolded = rest.Count > 1;
            foreach (var line in lines.Take(LinesAtFirst)) AddLine(speech, line);
            if (isFolded)
            {
                var others = UiParts.Add(speech, new VisualElement());
                VisualElement more = null;
                more = UiParts.AddButton(others, $"ほかの感想も読む（{rest.Count}）", () =>
                {
                    more.RemoveFromHierarchy();
                    foreach (var line in rest) AddLine(others, line);
                });
                more.AddToClassList("speech-more");
            }

            foreach (var line in lines.Skip(LinesAtFirst + (isFolded ? rest.Count : 0))) AddLine(speech, line);
        }

        private static void AddLine(VisualElement parent, string line)
        {
            foreach (var spoken in SpokenLine.Split(line)) SpeechBubble.AddTo(parent, spoken);
        }

        private void AddComparison()
        {
            var pair = UiParts.Add(page.Body, new VisualElement(), "story-pair");
            AddCaptioned(pair, earlierPhoto, "前の部屋");
            AddCaptioned(pair, photo, "今の部屋");
        }

        private static void AddCaptioned(VisualElement parent, Texture2D picture, string caption)
        {
            var side = UiParts.Add(parent, new VisualElement(), "story-side");
            UiParts.Add(side, new VisualElement(), "story-photo").style.backgroundImage = picture;
            UiParts.Add(side, new Label(caption), "story-caption");
        }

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
            if (earlierPhoto != null) SceneObjects.Destroy(earlierPhoto);
            photo = null;
            earlierPhoto = null;
        }
    }
}
