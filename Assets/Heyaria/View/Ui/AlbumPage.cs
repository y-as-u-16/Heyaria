using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>引き渡した部屋の一覧。新しいものから並べる。</summary>
    internal sealed class AlbumPage
    {
        private readonly CoverPage page;
        private readonly Func<AlbumEntry, Texture2D> loadThumbnail;
        private readonly List<Texture2D> thumbnails = new List<Texture2D>();

        /// <param name="parent">画面いっぱいの部品。</param>
        /// <param name="loadThumbnail">小さな写真を読む。無ければ null を返す。読んだものは、隠すときにこのページが捨てる。</param>
        public AlbumPage(VisualElement parent, Func<AlbumEntry, Texture2D> loadThumbnail)
        {
            this.loadThumbnail = loadThumbnail;
            page = new CoverPage(parent, "album", Hide);
        }

        public event Action<AlbumEntry> EntryPicked;

        public void Show(IReadOnlyList<AlbumEntry> entries)
        {
            Clear();
            if (entries.Count == 0) UiParts.AddProse(page.Body, "まだ写真がありません。依頼の部屋を引き渡すと、ここに残ります。", "page-text");
            foreach (var entry in entries.Reverse()) AddEntry(entry);
            page.Show("アルバム");
        }

        public void Hide()
        {
            page.Hide();
            Clear();
        }

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape) => page.Arrange(insets, isLandscape);

        private void AddEntry(AlbumEntry entry)
        {
            var card = UiParts.Add(page.Body, new VisualElement(), "album-card");
            card.AddManipulator(new Clickable(() => EntryPicked?.Invoke(entry)));
            var picture = UiParts.Add(card, new VisualElement { pickingMode = PickingMode.Ignore }, "album-photo");
            var thumbnail = loadThumbnail(entry);
            if (thumbnail != null)
            {
                thumbnails.Add(thumbnail);
                picture.style.backgroundImage = thumbnail;
            }

            var texts = UiParts.Add(card, new VisualElement { pickingMode = PickingMode.Ignore }, "album-texts");
            UiParts.Add(texts, new Label(entry.Name) { enableRichText = false, pickingMode = PickingMode.Ignore }, "home-name");
            UiParts.Add(texts, new Label(entry.Title) { enableRichText = false, pickingMode = PickingMode.Ignore }, "home-text");
            UiParts.Add(texts, new Label(entry.Date) { enableRichText = false, pickingMode = PickingMode.Ignore }, "album-date");
        }

        private void Clear()
        {
            page.Body.Clear();
            foreach (var thumbnail in thumbnails) SceneObjects.Destroy(thumbnail);
            thumbnails.Clear();
        }
    }
}
