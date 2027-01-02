using System;
using System.Collections.Generic;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>お題と雰囲気を選ぶシート。下のパネル（横向きでは右のパネル）の上に重ね、選んだ部屋を見比べられるようにする。</summary>
    internal sealed class StylePicker
    {
        private readonly VisualElement root;
        private readonly VisualElement cards;

        /// <param name="parent">画面いっぱいの部品。下のパネルを覆うため、そのあとに作る。</param>
        public StylePicker(VisualElement parent)
        {
            root = UiParts.Add(parent, new VisualElement { pickingMode = PickingMode.Ignore }, "decor", UiParts.HiddenClass);
            var sheet = UiParts.Add(root, new VisualElement(), "decor-panel", "style-sheet");
            var header = UiParts.Add(sheet, new VisualElement(), "decor-header");
            UiParts.Add(header, new Label("お題を選ぶ"), "decor-title");
            UiParts.AddButton(header, "×", Hide).AddToClassList("decor-close");
            cards = UiParts.Add(sheet, new VisualElement(), "style-cards");
        }

        public event Action<RoomStyle> Picked;

        public bool IsShown => !root.ClassListContains(UiParts.HiddenClass);

        /// <param name="choices">選べる雰囲気と、今の間取りの小さな絵。</param>
        public void Offer(IEnumerable<(RoomStyle Style, Texture2D Thumbnail)> choices)
        {
            cards.Clear();
            foreach (var choice in choices) AddCard(choice.Style, choice.Thumbnail);
        }

        public void Show() => root.RemoveFromClassList(UiParts.HiddenClass);

        public void Hide() => root.AddToClassList(UiParts.HiddenClass);

        /// <summary>今の雰囲気に印を付ける。</summary>
        public void Mark(RoomStyle style)
        {
            foreach (var card in cards.Children()) card.EnableInClassList("chosen", card.name == style.Id);
        }

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape) => UiParts.Arrange(root, insets, isLandscape);

        private void AddCard(RoomStyle style, Texture2D thumbnail)
        {
            var card = UiParts.Add(cards, new VisualElement { name = style.Id }, "style-card");
            card.AddManipulator(new Clickable(() => Picked?.Invoke(style)));
            UiParts.Add(card, new VisualElement { pickingMode = PickingMode.Ignore }, "style-thumbnail").style.backgroundImage = thumbnail;
            var names = UiParts.Add(card, new VisualElement { pickingMode = PickingMode.Ignore }, "style-names");
            UiParts.Add(names, new Label(style.Name) { pickingMode = PickingMode.Ignore }, "style-name");
            UiParts.Add(names, new Label(style.Theme.Name) { pickingMode = PickingMode.Ignore }, "style-theme");
        }
    }
}
