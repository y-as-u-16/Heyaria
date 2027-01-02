using System.Linq;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>お礼が届いたことと、新しく開いた依頼、つづきの手紙の知らせ。</summary>
    internal static class GiftNews
    {
        /// <summary>届いたものが無ければ、何も足さない。</summary>
        public static void AddTo(VisualElement parent, GiftArrival arrival)
        {
            if (arrival.IsEmpty) return;

            var news = UiParts.Add(parent, new VisualElement(), "page-news");
            foreach (var giver in arrival.Givers)
            {
                var row = UiParts.Add(news, new VisualElement(), "news-gift");
                UiParts.Add(row, new AccessoryIcon(giver.Gift.Furniture.Id), "news-icon");
                var texts = UiParts.Add(row, new VisualElement(), "news-texts");
                UiParts.Add(texts, new Label($"{giver.Name}のお礼: {giver.Gift.Furniture.Name}"), "news-title");
                UiParts.AddProse(texts, giver.Gift.Words, "news-text");
            }

            if (arrival.Givers.Count > 0) UiParts.AddProse(news, "どの部屋でも、小物の一覧から置けます。", "news-text");
            if (arrival.Opened.Count > 0) UiParts.AddProse(news, $"新しい依頼が開きました: {string.Join("、", arrival.Opened.Select(request => request.Name))}", "news-title");
            foreach (var letter in arrival.Letters)
            {
                UiParts.AddProse(news, $"{letter.Name}から、つづきの手紙が届きました", "news-title");
                UiParts.AddProse(news, $"「{letter.Title}」を、前に引き渡した部屋から作ります。", "news-text");
            }
        }
    }
}
